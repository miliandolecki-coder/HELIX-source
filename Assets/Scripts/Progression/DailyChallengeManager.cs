using System;
using BioDoku.Progression;

namespace BioDoku.Progression
{
    /// <summary>
    /// Defi quotidien : compléter 10 nouveaux niveaux -> +100 RP, une fois par
    /// jour. La progression et la date persistent dans PlayerProgressData.
    /// Concu pour evoluer vers plusieurs defis simultanes (kind + data par defi).
    /// </summary>
    public sealed class DailyChallengeManager
    {
        /// <summary>Objectif et recompense du defi ADN actuel.</summary>
        public const int Target = 10;
        public const int Reward = 100;

        private readonly PlayerProgressManager _progress;

        /// <summary>Catalogue des defis (un seul actif aujourd'hui, extensible).</summary>
        public System.Collections.Generic.IReadOnlyList<DailyChallengeData> Challenges { get; }

        /// <summary>Defi actuellement servi (le premier du catalogue).</summary>
        public DailyChallengeData Active { get; }

        /// <summary>Levee quand la progression atteint l'objectif (popup a afficher).</summary>
        public event Action ChallengeCompleted;

        public DailyChallengeManager(PlayerProgressManager progress)
        {
            _progress = progress;
            Active = new DailyChallengeData
            {
                id = "adn_new_levels",
                title = "Défi ADN du jour",
                description = "Compléter 10 nouveaux niveaux",
                kind = DailyChallengeKind.NewLevels,
                target = Target,
                rewardRp = Reward,
            };
            Challenges = new[] { Active };
        }

        // ---------------------------------------------------------------
        // Etat expose a l'UI
        // ---------------------------------------------------------------

        public int Progress => Math.Min(_progress.Data.dailyChallengeProgress, Target);
        public bool IsComplete => Progress >= Target;

        /// <summary>Objectif atteint, recompense pas encore reclamee.</summary>
        public bool HasPendingClaim
        {
            get
            {
                var d = _progress.Data;
                return d.dailyChallengeDate == TodayStr &&
                       d.dailyChallengeProgress >= Target &&
                       !d.dailyChallengeClaimed;
            }
        }

        public int RewardRp => Active.rewardRp;
        public string Title => Active.title;
        public string Description => Active.description;
        public int Streak => _progress.Data.dailyChallengeStreak;
        public int RpTotal => _progress.Data.dailyChallengeRpTotal;
        public int StatsCompleted => _progress.Data.stats.dailyChallengesCompleted;
        public int StatsBestStreak => _progress.Data.stats.dailyChallengeBestStreak;

        // ---------------------------------------------------------------
        // Logique
        // ---------------------------------------------------------------

        private static DateTime Today => DateTime.Now.Date;
        private static string TodayStr => Today.ToString("yyyy-MM-dd");

        private static DateTime ParseDate(string s) =>
            DateTime.TryParseExact(s, "yyyy-MM-dd", null,
                System.Globalization.DateTimeStyles.None, out var d) ? d.Date : DateTime.MinValue;

        /// <summary>
        /// Appele au lancement et avant chaque notification : si la date a
        /// change, la progression et le flag de reclamation sont reinitialises
        /// (nouveau defi du jour).
        /// </summary>
        public void EnsureToday()
        {
            var d = _progress.Data;
            if (d.dailyChallengeDate == TodayStr) return;
            d.dailyChallengeDate = TodayStr;
            d.dailyChallengeProgress = 0;
            d.dailyChallengeClaimed = false;
            _progress.Save.Save();
        }

        /// <summary>
        /// Appele par GameManager a chaque niveau reussi.
        /// isNewLevel : vrai uniquement si le niveau n'avait jamais ete termine
        /// (levelIndex >= completedCount avant enregistrement).
        /// </summary>
        public void NotifyLevelCompleted(bool isNewLevel)
        {
            EnsureToday();
            var d = _progress.Data;
            if (!isNewLevel || d.dailyChallengeClaimed || d.dailyChallengeProgress >= Target)
                return;

            d.dailyChallengeProgress++;
            _progress.Save.Save();
            if (d.dailyChallengeProgress >= Target)
                ChallengeCompleted?.Invoke();
        }

        /// <summary>Recupere la recompense (100 RP, une seule fois par jour).</summary>
        public int Claim()
        {
            EnsureToday();
            var d = _progress.Data;
            if (d.dailyChallengeProgress < Target || d.dailyChallengeClaimed) return 0;

            d.dailyChallengeClaimed = true;
            _progress.AddResearchPoints(Active.rewardRp);
            d.dailyChallengeRpTotal += Active.rewardRp;
            d.stats.dailyChallengesCompleted++;

            // Serie : consecutive si le defi d'hier a aussi ete reclame.
            if (ParseDate(d.dailyChallengeLastClaimDate) == Today.AddDays(-1))
                d.dailyChallengeStreak++;
            else
                d.dailyChallengeStreak = 1;
            d.dailyChallengeLastClaimDate = TodayStr;
            if (d.dailyChallengeStreak > d.stats.dailyChallengeBestStreak)
                d.stats.dailyChallengeBestStreak = d.dailyChallengeStreak;

            _progress.Save.Save();
            return Active.rewardRp;
        }

        // ---------------------------------------------------------------
        // Debug (menu Debug uniquement)
        // ---------------------------------------------------------------

        /// <summary>Remplit la progression a l'objectif (declenche la popup).</summary>
        public void DebugComplete()
        {
            EnsureToday();
            var d = _progress.Data;
            if (d.dailyChallengeClaimed) return;
            d.dailyChallengeProgress = Target;
            _progress.Save.Save();
            ChallengeCompleted?.Invoke();
        }

        /// <summary>Remet la progression et le flag de reclamation a zero.</summary>
        public void DebugReset()
        {
            var d = _progress.Data;
            d.dailyChallengeProgress = 0;
            d.dailyChallengeClaimed = false;
            _progress.Save.Save();
        }

        /// <summary>Decale la date du defi d'un jour : le prochain EnsureToday regenere.</summary>
        public void DebugChangeDate()
        {
            var d = _progress.Data;
            d.dailyChallengeDate = Today.AddDays(-1).ToString("yyyy-MM-dd");
            _progress.Save.Save();
        }

        /// <summary>Remet a zero les statistiques des defis quotidiens.</summary>
        public void DebugResetStats()
        {
            var d = _progress.Data;
            d.stats.dailyChallengesCompleted = 0;
            d.stats.dailyChallengeBestStreak = 0;
            d.dailyChallengeStreak = 0;
            d.dailyChallengeRpTotal = 0;
            _progress.Save.Save();
        }
    }
}
