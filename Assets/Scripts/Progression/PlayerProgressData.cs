using System;
using System.Collections.Generic;

namespace BioDoku.Progression
{
    /// <summary>
    /// Donnees de progression persistantes (serialisees en JSON par SaveManager).
    ///
    /// completedCount remplace l'ancienne liste completedLevels : la progression
    /// etant lineaire (prefixe contigu), un simple compteur suffit et reste
    /// efficace meme avec des centaines de niveaux.
    /// completedLevels est conserve pour la migration des anciennes sauvegardes.
    /// </summary>
    [Serializable]
    public class PlayerProgressData
    {
        /// <summary>Index 0-based du niveau en cours / dernier joue.</summary>
        public int currentLevelIndex;

        /// <summary>Nombre de niveaux termines (levels 1..N sont les indices 0..N-1).</summary>
        public int completedCount;

        /// <summary>Index 0-based le plus eleve jamais atteint.</summary>
        public int highestLevelIndex = -1;

        /// <summary>Monnaie virtuelle : Research Points.</summary>
        public int researchPoints;

        /// <summary>Nombre de chapitres debloques (>= 1). Sert aussi de bypass debug.</summary>
        public int unlockedChapterCount = 1;

        /// <summary>Temps de jeu total en secondes (cumulé pendant l'etat "Playing").</summary>
        public double totalPlaySeconds;

        /// <summary>Compteurs de statistiques (echecs, series, liaisons...).</summary>
        public StatisticsData stats = new StatisticsData();

        /// <summary>Etat des succes debloques (id + date).</summary>
        public List<AchievementRecord> achievements = new List<AchievementRecord>();

        /// <summary>Ids des themes de boutique possedes (cosmetique, aucun avantage).</summary>
        public List<string> ownedThemeIds = new List<string>();

        /// <summary>Theme cosmetique actuellement equipe (id ThemeData).</summary>
        public string equippedThemeId = "helix";

        /// <summary>Effets cosmétiques possédés / équipé (ids du catalogue boutique).</summary>
        public List<string> ownedEffectIds = new List<string>();
        public string equippedEffectId = string.Empty;

        /// <summary>Apparences de bases possédées / équipée.</summary>
        public List<string> ownedStyleIds = new List<string>();
        public string equippedStyleId = "classique";

        // ---- Recompense quotidienne ----

        /// <summary>Jour de la derniere connexion ("yyyy-MM-dd", heure locale).</summary>
        public string lastLoginDate = string.Empty;

        /// <summary>Jour de la derniere reclamation quotidienne ("yyyy-MM-dd").</summary>
        public string lastClaimDate = string.Empty;

        /// <summary>Serie de connexions consecutives en cours (1..7+).</summary>
        public int loginStreak;

        /// <summary>Total des RP gagnes via les recompenses quotidiennes.</summary>
        public int dailyRewardsRpTotal;

        // ---- Defi quotidien ----

        /// <summary>Date du defi en cours ("yyyy-MM-dd").</summary>
        public string dailyChallengeDate = string.Empty;

        /// <summary>Nouveaux niveaux completes aujourd'hui pour le defi (0..10).</summary>
        public int dailyChallengeProgress;

        /// <summary>Recompense du defi deja reclamee aujourd'hui.</summary>
        public bool dailyChallengeClaimed;

        /// <summary>Date de la derniere reclamation de defi ("yyyy-MM-dd").</summary>
        public string dailyChallengeLastClaimDate = string.Empty;

        /// <summary>Serie de defis consecutifs en cours.</summary>
        public int dailyChallengeStreak;

        /// <summary>Total des RP gagnes via les defis quotidiens.</summary>
        public int dailyChallengeRpTotal;

        // ---- Missions hebdomadaires ----

        /// <summary>Date de debut de la semaine courante ("yyyy-MM-dd", lundi).</summary>
        public string weeklyMissionsWeekStart = string.Empty;

        /// <summary>Progression par mission (index = ordre du catalogue).</summary>
        public List<int> weeklyMissionProgress = new List<int>();

        /// <summary>Recompenses deja reclamees cette semaine (par mission).</summary>
        public List<bool> weeklyMissionClaimed = new List<bool>();

        /// <summary>Historique : total des missions hebdo terminees.</summary>
        public int weeklyMissionsCompletedTotal;

        /// <summary>Total des RP gagnes via les missions hebdomadaires.</summary>
        public int weeklyMissionRpTotal;

        /// <summary>Meilleure semaine : max de missions completees en une semaine.</summary>
        public int weeklyMissionBestWeek;

        // ---- Codex Scientifique ----

        /// <summary>Fiches du codex debloquees (id + date de deblocage).</summary>
        public List<CodexUnlockRecord> codexUnlocks = new List<CodexUnlockRecord>();

        // ---- Quiz du Codex ----

        /// <summary>Resultats par quiz (quizId = entryId de la fiche Codex).</summary>
        public List<QuizRecord> quizRecords = new List<QuizRecord>();

        /// <summary>Total des RP gagnes via les quiz (anti-farm inclus).</summary>
        public int quizRpTotal;

        /// <summary>Nombre de runs de quiz a 100 %.</summary>
        public int quizPerfectCount;

        // ---- Energie Scientifique ----
        /// <summary>Energe actuelle (0..3).</summary>
        public int energy = 3;
        /// <summary>Ticks UTC de la prochaine regeneration (0 = plein).</summary>
        public long energyNextRegenTicks;
        /// <summary>Date (yyyy-MM-dd) du compteur journalier des gains quiz.</summary>
        public string energyQuizDate = string.Empty;
        /// <summary>Energe gagnees par quiz aujourd'hui (plafond 3).</summary>
        public int energyQuizToday;
        /// <summary>Total d'energie consommee (defaites).</summary>
        public int energyConsumedTotal;
        /// <summary>Total d'energie recuperee (regen + quiz + boutique).</summary>
        public int energyRecoveredTotal;
        /// <summary>Energe recuperee via les quiz (sous-ensemble de recovered).</summary>
        public int energyQuizTotal;

        /// <summary>Puzzles du chapitre ARN (mode U) termines.</summary>
        public int rnaLevelsCompleted;

        /// <summary>Progression du puzzle en cours.</summary>
        public string inProgressLevelId;
        public string inProgressValues;

        /// <summary>ANCIEN format : liste des niveaux termines. Migration automatique au chargement.</summary>
        public List<int> completedLevels = new List<int>();
    }

    /// <summary>Fiche du Codex debloquee : id de l'entree + date ("yyyy-MM-dd").</summary>
    [Serializable]
    public class CodexUnlockRecord
    {
        public string id;
        public string date;
    }

    /// <summary>Historique d'un quiz : tentatives, meilleur %, fois complete.</summary>
    [Serializable]
    public class QuizRecord
    {
        public string quizId;
        public int bestPercent;
        public int attempts;
        public int timesCompleted;

        /// <summary>Meilleur palier de RP deja distribue (anti-farm + progression).</summary>
        public int rpEarned;
    }
}
