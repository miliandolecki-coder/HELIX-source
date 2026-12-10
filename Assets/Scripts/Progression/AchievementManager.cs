using System;
using System.Collections.Generic;
using UnityEngine;

namespace BioDoku.Progression
{
    /// <summary>
    /// Gestion des succes : definitions (AchievementDatabase ou defauts),
    /// evaluation des conditions, etat persistant dans PlayerProgressData.
    ///
    /// Pour ajouter un succes : nouvelle entree dans l'asset
    /// Resources/Progression/AchievementDatabase (ou DefaultSet).
    /// Pour une nouvelle condition : nouveau cas dans ConditionMet/GetProgress.
    /// </summary>
    public sealed class AchievementManager
    {
        private const string DatabasePath = "Progression/AchievementDatabase";

        private readonly List<AchievementDefinition> _definitions = new List<AchievementDefinition>();
        private readonly ChapterManager _chapters;

        public IReadOnlyList<AchievementDefinition> All => _definitions;

        public AchievementManager(ChapterManager chapters)
        {
            _chapters = chapters;

            var db = Resources.Load<AchievementDatabase>(DatabasePath);
            if (db != null && db.achievements != null && db.achievements.Length > 0)
                _definitions.AddRange(db.achievements);
            else
                _definitions.AddRange(AchievementDatabase.DefaultSet());
        }

        public bool IsUnlocked(string id, PlayerProgressData data)
            => FindRecord(id, data)?.unlocked == true;

        /// <summary>
        /// Evaluate toutes les conditions et débloque les succes nouvellement
        /// acquis. Retourne la liste des succes vient de se debloquer.
        /// </summary>
        public List<AchievementDefinition> Evaluate(PlayerProgressData data)
        {
            var fresh = new List<AchievementDefinition>();
            foreach (var def in _definitions)
            {
                if (IsUnlocked(def.id, data)) continue;
                if (!ConditionMet(def, data)) continue;

                var record = EnsureRecord(def.id, data);
                record.unlocked = true;
                record.unlockDate = DateTime.UtcNow.ToString("o");
                fresh.Add(def);
            }
            return fresh;
        }

        /// <summary>Progression affichee dans le menu : (actuel, cible).</summary>
        public (int current, int target) GetProgress(AchievementDefinition def, PlayerProgressData data)
        {
            switch (def.condition)
            {
                case AchievementCondition.TotalLevelsCompleted:
                    return (data.completedCount, def.threshold);
                case AchievementCondition.WinStreak:
                    return (data.stats.currentWinStreak, def.threshold);
                case AchievementCondition.ExpertLevelsCompleted:
                    return (data.stats.expertLevelsCompleted, def.threshold);
                case AchievementCondition.AllChaptersUnlocked:
                    int unlocked = 0;
                    for (int i = 0; i < _chapters.Count; i++)
                        if (_chapters.IsUnlocked(i, data)) unlocked++;
                    return (unlocked, _chapters.Count);
                case AchievementCondition.QuizCompleted:
                    return (QuizStats(data).completed, def.threshold);
                case AchievementCondition.QuizPerfectRuns:
                    return (data.quizPerfectCount, def.threshold);
                case AchievementCondition.QuizRpEarned:
                    return (data.quizRpTotal, def.threshold);
                case AchievementCondition.CodexMastered:
                    return (QuizStats(data).mastered, def.threshold);
                case AchievementCondition.EnergyQuizRecovered:
                    return (data.energyQuizTotal, def.threshold);
                case AchievementCondition.EnergyRecoveredTotal:
                    return (data.energyRecoveredTotal, def.threshold);
                case AchievementCondition.EnergyConsumedTotal:
                    return (data.energyConsumedTotal, def.threshold);
                case AchievementCondition.RnaLevelsCompleted:
                    return (data.rnaLevelsCompleted, def.threshold);
                default:
                    return (0, def.threshold);
            }
        }

        // ---------------------------------------------------------------
        // Debug
        // ---------------------------------------------------------------

        public void UnlockAll(PlayerProgressData data)
        {
            foreach (var def in _definitions)
            {
                var record = EnsureRecord(def.id, data);
                if (!record.unlocked)
                {
                    record.unlocked = true;
                    record.unlockDate = DateTime.UtcNow.ToString("o");
                }
            }
        }

        public void ResetAll(PlayerProgressData data) => data.achievements.Clear();

        // ---------------------------------------------------------------
        // Interne
        // ---------------------------------------------------------------

        private bool ConditionMet(AchievementDefinition def, PlayerProgressData data)
        {
            switch (def.condition)
            {
                case AchievementCondition.TotalLevelsCompleted:
                    return data.completedCount >= def.threshold;
                case AchievementCondition.WinStreak:
                    return data.stats.currentWinStreak >= def.threshold;
                case AchievementCondition.ExpertLevelsCompleted:
                    return data.stats.expertLevelsCompleted >= def.threshold;
                case AchievementCondition.AllChaptersUnlocked:
                    for (int i = 0; i < _chapters.Count; i++)
                        if (!_chapters.IsUnlocked(i, data)) return false;
                    return true;
                case AchievementCondition.QuizCompleted:
                    return QuizStats(data).completed >= def.threshold;
                case AchievementCondition.QuizPerfectRuns:
                    return data.quizPerfectCount >= def.threshold;
                case AchievementCondition.QuizRpEarned:
                    return data.quizRpTotal >= def.threshold;
                case AchievementCondition.CodexMastered:
                    return QuizStats(data).mastered >= def.threshold;
                case AchievementCondition.EnergyQuizRecovered:
                    return data.energyQuizTotal >= def.threshold;
                case AchievementCondition.EnergyRecoveredTotal:
                    return data.energyRecoveredTotal >= def.threshold;
                case AchievementCondition.EnergyConsumedTotal:
                    return data.energyConsumedTotal >= def.threshold;
                case AchievementCondition.RnaLevelsCompleted:
                    return data.rnaLevelsCompleted >= def.threshold;
                default:
                    return false;
            }
        }

        /// <summary>Stats quiz : nb de runs termines + fiches avec un 100 %.</summary>
        private static (int completed, int mastered) QuizStats(PlayerProgressData data)
        {
            int completed = 0;
            var masteredIds = new List<string>();
            foreach (var r in data.quizRecords)
            {
                completed += r.timesCompleted;
                if (r.bestPercent >= 100)
                {
                    string entryId = r.quizId != null && r.quizId.Contains(":")
                        ? r.quizId.Substring(0, r.quizId.IndexOf(':')) : r.quizId;
                    if (!masteredIds.Contains(entryId)) masteredIds.Add(entryId);
                }
            }
            return (completed, masteredIds.Count);
        }

        private AchievementRecord FindRecord(string id, PlayerProgressData data)
        {
            if (data.achievements == null) return null;
            foreach (var r in data.achievements)
                if (r.id == id) return r;
            return null;
        }

        private AchievementRecord EnsureRecord(string id, PlayerProgressData data)
        {
            var record = FindRecord(id, data);
            if (record != null) return record;
            record = new AchievementRecord { id = id };
            data.achievements.Add(record);
            return record;
        }
    }
}
