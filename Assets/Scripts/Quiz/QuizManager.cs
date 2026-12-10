using System;
using System.Collections.Generic;
using BioDoku.Energy;
using BioDoku.Progression;
using UnityEngine;

namespace BioDoku.Quiz
{
    /// <summary>
    /// Gestionnaire des quiz : catalogue (ScriptableObjects), association
    /// fiche Codex -> quiz, persistance des resultats dans PlayerProgressData.
    /// </summary>
    public sealed class QuizManager
    {
        private readonly PlayerProgressManager _progress;
        private static readonly List<QuizData> Empty = new List<QuizData>();

        /// <summary>Source d'energie (optionnelle, injectee par MenuManager).</summary>
        public EnergyManager Energy { get; set; }

        /// <summary>+1 si le dernier quiz a rapporte une energie (affichage resultat).</summary>
        public int LastQuizEnergyGain { get; private set; }

        public IReadOnlyList<QuizData> Quizzes { get; }

        public QuizManager(PlayerProgressManager progress)
        {
            _progress = progress;
            var db = Resources.Load<QuizDatabase>("Quizzes/QuizDatabase");
            Quizzes = db != null ? db.quizzes : Empty;
            Debug.Log($"Quiz database loaded : {Quizzes.Count} quiz");
        }

        /// <summary>Quiz associe a une fiche du Codex (null si aucun).</summary>
        public QuizData FindQuiz(string entryId)
        {
            if (string.IsNullOrEmpty(entryId)) return null;
            for (int i = 0; i < Quizzes.Count; i++)
            {
                var q = Quizzes[i];
                if (q != null && q.entryId == entryId) return q;
            }
            return null;
        }

        /// <summary>Historique d'un quiz (null si jamais joue).</summary>
        public QuizRecord GetRecord(string quizId)
        {
            var records = _progress.Data.quizRecords;
            for (int i = 0; i < records.Count; i++)
                if (records[i].quizId == quizId) return records[i];
            return null;
        }

        /// <summary>
        /// Palier de RP selon le pourcentage : 100->50, 90->40, 80->30, 70->20, 60->10, sinon 0.
        /// </summary>
        public static int RewardForPercent(int percent)
        {
            if (percent >= 100) return 50;
            if (percent >= 90) return 40;
            if (percent >= 80) return 30;
            if (percent >= 70) return 20;
            if (percent >= 60) return 10;
            return 0;
        }

        /// <summary>
        /// Enregistre un quiz termine : tentatives, meilleur %, fois complete,
        /// recompense RP anti-farm (palier - deja distribue).
        /// Retourne les RP reellement gagnes ce coup-ci.
        /// </summary>
        public int RecordResult(string quizId, int correct, int total)
        {
            if (string.IsNullOrEmpty(quizId) || total <= 0) return 0;
            int percent = Mathf.RoundToInt(correct * 100f / total);

            var rec = GetRecord(quizId);
            if (rec == null)
            {
                rec = new QuizRecord { quizId = quizId };
                _progress.Data.quizRecords.Add(rec);
            }
            rec.attempts++;
            rec.timesCompleted++;
            if (percent > rec.bestPercent) rec.bestPercent = percent;
            if (percent >= 100) _progress.Data.quizPerfectCount++;

            // Anti-farm : on ne donne que la difference avec le meilleur palier deja touche.
            int tier = RewardForPercent(percent);
            int gained = Mathf.Max(0, tier - rec.rpEarned);
            if (gained > 0)
            {
                rec.rpEarned = tier;
                _progress.Data.quizRpTotal += gained;
                _progress.AddResearchPoints(gained);
            }

            _progress.Save.Save();
            _progress.RefreshAchievements();

            // Energie Scientifique : quiz >= 80 % => +1 energie (quota journalier gere).
            LastQuizEnergyGain = 0;
            if (Energy != null && percent >= EnergyManager.QuizMinPercent && Energy.TryGainFromQuiz(percent))
                LastQuizEnergyGain = 1;

            return gained;
        }

        /// <summary>Meilleur pourcentage enregistre pour un quiz (-1 si jamais joue).</summary>
        public int BestPercentForQuiz(string quizId)
        {
            var rec = GetRecord(quizId);
            return rec != null ? rec.bestPercent : -1;
        }

        // ---------------------------------------------------------------
        // Debug
        // ---------------------------------------------------------------

        /// <summary>Simule un quiz parfait sur la difficulte la plus peuplee d'une fiche.</summary>
        public void DebugForcePerfect(string entryId)
        {
            var quiz = FindQuiz(entryId);
            if (quiz == null || quiz.questions == null) return;

            // Choisit la difficulte avec le plus de questions.
            int bestDiff = 0, bestCount = -1;
            for (int d = 0; d < 4; d++)
            {
                int c = 0;
                foreach (var q in quiz.questions)
                    if (q != null && (int)q.difficulty == d) c++;
                if (c > bestCount) { bestCount = c; bestDiff = d; }
            }
            if (bestCount <= 0) return;
            RecordResult($"{entryId}:{bestDiff}", bestCount, bestCount);
        }

        /// <summary>Debug : remet a zero les RP deja distribues (recompenses rejouables).</summary>
        public void DebugResetQuizRewards()
        {
            foreach (var r in _progress.Data.quizRecords) r.rpEarned = 0;
            _progress.Save.Save();
        }

        /// <summary>Debug : efface tout l'historique quiz (records, RP, parfaits).</summary>
        public void DebugResetQuizStats()
        {
            _progress.Data.quizRecords.Clear();
            _progress.Data.quizRpTotal = 0;
            _progress.Data.quizPerfectCount = 0;
            _progress.Save.Save();
        }

        /// <summary>Nombre total de quiz termines (toutes fiches).</summary>
        public int TotalQuizzesCompleted
        {
            get
            {
                int n = 0;
                foreach (var r in _progress.Data.quizRecords) n += r.timesCompleted;
                return n;
            }
        }

        /// <summary>Meilleur score (%) d'un quiz precis (-1 si jamais joue).</summary>
        public int BestPercentFor(string quizId)
        {
            var rec = GetRecord(quizId);
            return rec != null ? rec.bestPercent : -1;
        }

        /// <summary>Score moyen (%) des meilleurs scores par quiz (-1 si aucun).</summary>
        public int AverageBestPercent
        {
            get
            {
                int sum = 0, n = 0;
                foreach (var r in _progress.Data.quizRecords)
                {
                    if (r.timesCompleted <= 0) continue;
                    sum += r.bestPercent;
                    n++;
                }
                return n > 0 ? Mathf.RoundToInt((float)sum / n) : -1;
            }
        }

        /// <summary>
        /// Meilleur score (%) toutes difficultes confondues pour une fiche
        /// (quizId = "entryId" legacy ou "entryId:difficulty"). -1 si jamais joue.
        /// </summary>
        public int BestPercentForEntry(string entryId)
        {
            if (string.IsNullOrEmpty(entryId)) return -1;
            string prefix = entryId + ":";
            int best = -1;
            foreach (var r in _progress.Data.quizRecords)
            {
                if (r.quizId == entryId || r.quizId.StartsWith(prefix))
                    if (r.bestPercent > best) best = r.bestPercent;
            }
            return best;
        }
    }
}
