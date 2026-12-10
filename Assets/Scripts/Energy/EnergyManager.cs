using System;
using System.Collections.Generic;
using BioDoku.Progression;
using UnityEngine;

namespace BioDoku.Energy
{
    /// <summary>
    /// Energie Scientifique : 3 points max, perdus a l'echec d'un niveau,
    /// regen 1/h (fonctionne jeu ferme — calcul paresseux sur DateTime.UtcNow),
    /// recuperables via quiz (>=80 %, 3/jour max) ou boutique (RP).
    /// Aucun autre system n'est modifie : ecoute LevelFailed, expose Changed.
    /// </summary>
    public sealed class EnergyManager
    {
        public const int MaxEnergy = 3;
        private const double RegenSeconds = 3600.0; // 1 energie / heure
        private const int DailyQuizCap = 3;
        public const int QuizMinPercent = 80;

        private readonly PlayerProgressManager _progress;

        /// <summary>Leve a chaque changement d'energie (UI a rafraichir).</summary>
        public event Action Changed;

        public EnergyManager(PlayerProgressManager progress)
        {
            _progress = progress;
            _progress.LevelFailed += OnLevelFailed;

            var d = _progress.Data;
            if (d.energy < 0) d.energy = 0;
            if (d.energy > MaxEnergy) d.energy = MaxEnergy;
            if (d.energyNextRegenTicks == 0) d.energyNextRegenTicks = NextRegenTicks();
            else if (d.energy >= MaxEnergy) d.energyNextRegenTicks = 0;
        }

        private PlayerProgressData D => _progress.Data;

        public int Max => MaxEnergy;

        /// <summary>Energe courante (declenche la regen si l'heure est passee).</summary>
        public int Current
        {
            get { Tick(); return D.energy; }
        }

        public bool CanPlay => Current > 0;

        /// <summary>Secondes restantes avant la prochaine regeneration (0 si plein).</summary>
        public double SecondsToNext
        {
            get
            {
                Tick();
                if (D.energy >= MaxEnergy || D.energyNextRegenTicks <= 0) return 0;
                return Math.Max(0.0, (D.energyNextRegenTicks - DateTime.UtcNow.Ticks) / (double)TimeSpan.TicksPerSecond);
            }
        }

        /// <summary>Gains quiz restants aujourd'hui (plafond 3).</summary>
        public int QuizRemainingToday
        {
            get
            {
                RollQuizDay();
                return Mathf.Max(0, DailyQuizCap - D.energyQuizToday);
            }
        }

        // ---------------------------------------------------------------
        // Regeneration (lazy : pas de timer, marche jeu ferme)
        // ---------------------------------------------------------------

        private void Tick()
        {
            if (D.energy >= MaxEnergy) { D.energyNextRegenTicks = 0; return; }
            long now = DateTime.UtcNow.Ticks;
            if (D.energyNextRegenTicks <= 0) { D.energyNextRegenTicks = NextRegenTicks(); return; }
            if (now < D.energyNextRegenTicks) return;

            while (D.energy < MaxEnergy && now >= D.energyNextRegenTicks)
            {
                D.energy++;
                D.energyRecoveredTotal++;
                D.energyNextRegenTicks += (long)(RegenSeconds * TimeSpan.TicksPerSecond);
            }
            if (D.energy >= MaxEnergy) D.energyNextRegenTicks = 0;
            Changed?.Invoke();
            _progress.Save.Save();
        }

        private static long NextRegenTicks() =>
            DateTime.UtcNow.Ticks + (long)(RegenSeconds * TimeSpan.TicksPerSecond);

        // ---------------------------------------------------------------
        // Perte / gains
        // ---------------------------------------------------------------

        private void OnLevelFailed()
        {
            if (Current <= 0) return;
            D.energy--;
            D.energyConsumedTotal++;
            D.energyNextRegenTicks = D.energy < MaxEnergy ? NextRegenTicks() : 0;
            Changed?.Invoke();
            _progress.Save.Save();
        }

        /// <summary>Appel par le quiz : +1 energie si score >= 80 % et quota du jour.</summary>
        /// <returns>true si une energie a ete gagnee.</returns>
        public bool TryGainFromQuiz(int percent)
        {
            if (percent < QuizMinPercent) return false;
            Tick();
            if (D.energy >= MaxEnergy) return false;
            RollQuizDay();
            if (D.energyQuizToday >= DailyQuizCap) return false;

            D.energyQuizToday++;
            D.energy++;
            D.energyQuizTotal++;
            D.energyRecoveredTotal++;
            if (D.energy >= MaxEnergy) D.energyNextRegenTicks = 0;
            Changed?.Invoke();
            _progress.Save.Save();
            return true;
        }

        /// <summary>Boutique : +1 energie pour 100 RP (si pas plein).</summary>
        public bool BuyOne()
        {
            Tick();
            if (D.energy >= MaxEnergy || !_progress.TrySpendResearchPoints(100)) return false;
            D.energy++;
            D.energyRecoveredTotal++;
            if (D.energy >= MaxEnergy) D.energyNextRegenTicks = 0;
            Changed?.Invoke();
            _progress.Save.Save();
            return true;
        }

        /// <summary>Boutique : +3 energies pour 250 RP (plafond respecte).</summary>
        public bool BuyThree()
        {
            Tick();
            int missing = MaxEnergy - D.energy;
            if (missing <= 0 || !_progress.TrySpendResearchPoints(250)) return false;
            int gained = Mathf.Min(3, missing);
            D.energy += gained;
            D.energyRecoveredTotal += gained;
            if (D.energy >= MaxEnergy) D.energyNextRegenTicks = 0;
            Changed?.Invoke();
            _progress.Save.Save();
            return true;
        }

        /// <summary>Boutique : recharge complete a 3 pour 500 RP.</summary>
        public bool ShopRefill()
        {
            Tick();
            if (D.energy >= MaxEnergy || !_progress.TrySpendResearchPoints(500)) return false;
            int gained = MaxEnergy - D.energy;
            D.energy = MaxEnergy;
            D.energyRecoveredTotal += gained;
            D.energyNextRegenTicks = 0;
            Changed?.Invoke();
            _progress.Save.Save();
            return true;
        }

        /// <summary>Boutique : recharge complete a 3 pour 250 RP (si manquant).</summary>
        public bool BuyRefill()
        {
            Tick();
            if (D.energy >= MaxEnergy || !_progress.TrySpendResearchPoints(250)) return false;
            int gained = MaxEnergy - D.energy;
            D.energy = MaxEnergy;
            D.energyRecoveredTotal += gained;
            D.energyNextRegenTicks = 0;
            Changed?.Invoke();
            _progress.Save.Save();
            return true;
        }

        private void RollQuizDay()
        {
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            if (D.energyQuizDate != today) { D.energyQuizDate = today; D.energyQuizToday = 0; }
        }

        // ---------------------------------------------------------------
        // Debug
        // ---------------------------------------------------------------

        public void DebugAdd(int n = 1)
        {
            Tick();
            D.energy = Mathf.Min(MaxEnergy, D.energy + n);
            if (D.energy >= MaxEnergy) D.energyNextRegenTicks = 0;
            Changed?.Invoke(); _progress.Save.Save();
        }

        public void DebugRemove(int n = 1)
        {
            Tick();
            D.energy = Mathf.Max(0, D.energy - n);
            D.energyNextRegenTicks = D.energy < MaxEnergy ? NextRegenTicks() : 0;
            Changed?.Invoke(); _progress.Save.Save();
        }

        public void DebugSet(int value)
        {
            Tick();
            D.energy = Mathf.Clamp(value, 0, MaxEnergy);
            D.energyNextRegenTicks = D.energy < MaxEnergy ? NextRegenTicks() : 0;
            Changed?.Invoke(); _progress.Save.Save();
        }

        /// <summary>Avance l'horloge de regeneration d'1 heure (test offline).</summary>
        public void DebugAdvanceHour()
        {
            D.energyNextRegenTicks -= (long)(RegenSeconds * TimeSpan.TicksPerSecond);
            Tick();
            Changed?.Invoke();
        }
    }
}
