using System;
using BioDoku.Progression;

namespace BioDoku.Shop
{
    /// <summary>
    /// Recompense quotidienne : serie de 7 jours (50 -> 500 RP), remise a zero
    /// apres un jour manque, anti double-reclamation par date. Persiste dans
    /// PlayerProgressData (lastLoginDate / lastClaimDate / loginStreak).
    /// </summary>
    public sealed class DailyRewardManager
    {
        /// <summary>Recompenses RP par jour de serie (index 0 = Jour 1).</summary>
        public static readonly int[] Rewards = { 50, 75, 100, 125, 150, 200, 500 };

        private readonly PlayerProgressManager _progress;

        public DailyRewardManager(PlayerProgressManager progress) => _progress = progress;

        // ---------------------------------------------------------------
        // Etat expose a l'UI
        // ---------------------------------------------------------------

        /// <summary>Jour de serie courant : 1..7 (le 8+ boucle sur 7).</summary>
        public int CurrentDay
        {
            get
            {
                int s = _progress.Data.loginStreak;
                return s <= 0 ? 1 : ((s - 1) % Rewards.Length) + 1;
            }
        }

        /// <summary>RP de la recompense du jour courant.</summary>
        public int PendingReward => Rewards[CurrentDay - 1];

        /// <summary>Série de connexions en cours (avant reset du jour 7).</summary>
        public int Streak => _progress.Data.loginStreak;

        /// <summary>Jour de serie qui sera servi au prochain claim (1..7).</summary>
        public int NextDay => CurrentDay;

        /// <summary>True si la recompense du jour n'a pas encore ete reclamee.</summary>
        public bool HasPendingClaim
        {
            get
            {
                var d = _progress.Data;
                return ParseDate(d.lastClaimDate) < Today &&
                       ParseDate(d.lastClaimDate) <= ParseDate(d.lastLoginDate);
            }
        }

        /// <summary>Total des RP gagnes via les recompenses quotidiennes.</summary>
        public int TotalDailyRp => _progress.Data.dailyRewardsRpTotal;

        /// <summary>Compteur de reclamations (pour l'ecran statistiques).</summary>
        public int StatsDailyClaims => _progress.Data.stats.dailyRewardsClaimed;

        /// <summary>Meilleure serie de connexions (pour l'ecran statistiques).</summary>
        public int StatsBestStreak => _progress.Data.stats.bestLoginStreak;

        /// <summary>Jour de serie de la derniere reclamation (0 = jamais).</summary>
        public int LastClaimedDay { get; private set; }

        // ---------------------------------------------------------------
        // Logique
        // ---------------------------------------------------------------

        private static DateTime Today => DateTime.Now.Date;

        private static DateTime ParseDate(string s) =>
            DateTime.TryParseExact(s, "yyyy-MM-dd", null,
                System.Globalization.DateTimeStyles.None, out var d) ? d.Date : DateTime.MinValue;

        private static string Fmt(DateTime d) => d.ToString("yyyy-MM-dd");

        /// <summary>
        /// Appele au lancement : avance la serie si un nouveau jour est commence.
        /// Ne reclame rien — la popup attend le clic [RECLAMER].
        /// Garde anti-triche : une date de claim dans le futur (horloge reculée)
        /// bloque toute nouvelle reclamation tant que le jour n'est pas depasse.
        /// </summary>
        public void RefreshOnLaunch()
        {
            var d = _progress.Data;
            if (ParseDate(d.lastClaimDate) >= Today) return; // deja reclame / futur

            var lastLogin = ParseDate(d.lastLoginDate);
            if (lastLogin == Today) return;                  // deja connecte aujourd'hui

            if (lastLogin == Today.AddDays(-1))
                d.loginStreak++;
            else
                d.loginStreak = 1;                            // trou ou premiere connexion

            d.lastLoginDate = Fmt(Today);
            _progress.Save.Save();
        }

        /// <summary>
        /// Reclame la recompense du jour. Retourne les RP gagnes (0 si deja reclame).
        /// </summary>
        public int Claim()
        {
            var d = _progress.Data;
            if (ParseDate(d.lastClaimDate) >= Today) return 0;

            RefreshOnLaunch();
            int day = CurrentDay;
            int rp = Rewards[day - 1];
            bool isDay7 = day == Rewards.Length;

            _progress.AddResearchPoints(rp);

            d.lastClaimDate = Fmt(Today);
            d.dailyRewardsRpTotal += rp;
            d.stats.dailyRewardsClaimed++;
            if (d.loginStreak > d.stats.bestLoginStreak)
                d.stats.bestLoginStreak = d.loginStreak;
            _progress.Save.Save();

            LastClaimedDay = day;
            ClaimedDay7 = isDay7;
            return rp;
        }

        /// <summary>True si la derniere reclamation concernait le Jour 7.</summary>
        public bool ClaimedDay7 { get; private set; }

        // ---------------------------------------------------------------
        // Debug (menu Debug uniquement)
        // ---------------------------------------------------------------

        /// <summary>Simule une connexion demain : la serie avancera d'un cran.</summary>
        public void DebugAdvanceDay() => ShiftDates(-1);

        /// <summary>Simule un jour manque : la serie repartira au Jour 1.</summary>
        public void DebugRewindDay() => ShiftDates(-2);

        private void ShiftDates(int daysAgo)
        {
            var d = _progress.Data;
            var past = Fmt(Today.AddDays(daysAgo));
            d.lastLoginDate = past;
            d.lastClaimDate = past; // autorise une nouvelle reclamation "demain"
            _progress.Save.Save();
        }

        /// <summary>Remet la serie a zero (prochain lancement = Jour 1).</summary>
        public void DebugResetStreak()
        {
            var d = _progress.Data;
            d.loginStreak = 0;
            d.lastLoginDate = string.Empty;
            d.lastClaimDate = string.Empty;
            _progress.Save.Save();
        }

        /// <summary>Place le joueur au seuil du Jour 7 (prochain claim = 500 RP).</summary>
        public void DebugSimulateDay7()
        {
            var d = _progress.Data;
            d.loginStreak = Rewards.Length - 1;
            var past = Fmt(Today.AddDays(-1));
            d.lastLoginDate = past;
            d.lastClaimDate = past;
            _progress.Save.Save();
        }

        /// <summary>Debug : garantit une reclamation (avance le jour si besoin).</summary>
        public int DebugClaim()
        {
            if (!HasPendingClaim) ShiftDates(-1);
            RefreshOnLaunch();
            return Claim();
        }
    }
}
