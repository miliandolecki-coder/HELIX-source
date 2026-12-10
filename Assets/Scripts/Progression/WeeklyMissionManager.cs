using System;
using System.Collections.Generic;
using BioDoku.Data;
using BioDoku.Progression;

namespace BioDoku.Progression
{
    /// <summary>
    /// Missions hebdomadaires : 3 missions par semaine (lundi -> dimanche),
    /// progression par niveaux reussis, recompenses RP ou theme, reset
    /// automatique chaque lundi. Etat persiste dans PlayerProgressData.
    /// Concu pour accueillir d'autres kinds (ARN, Mutation, CRISPR, saisonnier).
    /// </summary>
    public sealed class WeeklyMissionManager
    {
        private readonly PlayerProgressManager _progress;
        private readonly Func<string, bool> _unlockTheme;

        /// <summary>Catalogue des missions de la semaine (index = cle de progression).</summary>
        public IReadOnlyList<WeeklyMissionData> Missions { get; }

        /// <summary>Leve quand une mission atteint son objectif (popup a afficher).</summary>
        public event Action<int> MissionCompleted;

        /// <param name="unlockTheme">Callback ThemeManager.UnlockTheme pour les
        /// recompenses de type Theme (optionnel).</param>
        public WeeklyMissionManager(PlayerProgressManager progress,
            Func<string, bool> unlockTheme = null)
        {
            _progress = progress;
            _unlockTheme = unlockTheme;

            Missions = new[]
            {
                new WeeklyMissionData
                {
                    id = "levels_50",
                    title = "Marathon Hebdo",
                    description = "Compléter 50 niveaux",
                    kind = WeeklyMissionKind.LevelsCompleted,
                    target = 50,
                    reward = new WeeklyRewardData
                        { kind = WeeklyRewardKind.ResearchPoints, rpAmount = 500 },
                },
                new WeeklyMissionData
                {
                    id = "dna_20",
                    title = "Chasseur d'ADN",
                    description = "Terminer 20 niveaux avec liaisons ADN",
                    kind = WeeklyMissionKind.LevelsWithDnaLinks,
                    target = 20,
                    reward = new WeeklyRewardData
                        { kind = WeeklyRewardKind.ResearchPoints, rpAmount = 500 },
                },
                new WeeklyMissionData
                {
                    id = "levels_100",
                    title = "Centurion",
                    description = "Compléter 100 niveaux",
                    kind = WeeklyMissionKind.LevelsCompleted,
                    target = 100,
                    reward = new WeeklyRewardData
                        { kind = WeeklyRewardKind.Theme, themeId = "cryogenie" },
                },
            };
        }

        // ---------------------------------------------------------------
        // Semaine courante (lundi -> dimanche)
        // ---------------------------------------------------------------

        private static DateTime Today => DateTime.Now.Date;

        /// <summary>Lundi de la semaine courante.</summary>
        public static DateTime WeekStart()
        {
            int diff = ((int)Today.DayOfWeek + 6) % 7; // lundi = 0
            return Today.AddDays(-diff);
        }

        /// <summary>Libelle d'affichage : "Semaine du 12/01/2026".</summary>
        public string WeekLabel => $"Semaine du {WeekStart():dd/MM/yyyy}";

        /// <summary>
        /// Si la date de semaine stockee n'est plus la semaine courante :
        /// remise a zero des progressions et des flags de reclamation.
        /// </summary>
        public void EnsureWeek()
        {
            var d = _progress.Data;
            string weekStart = WeekStart().ToString("yyyy-MM-dd");
            if (d.weeklyMissionsWeekStart == weekStart) return;

            d.weeklyMissionsWeekStart = weekStart;
            d.weeklyMissionProgress = new List<int>(new int[Missions.Count]);
            d.weeklyMissionClaimed = new List<bool>(new bool[Missions.Count]);
            _progress.Save.Save();
        }

        // ---------------------------------------------------------------
        // Etat expose a l'UI
        // ---------------------------------------------------------------

        public int GetProgress(int index)
        {
            var list = _progress.Data.weeklyMissionProgress;
            return index >= 0 && index < list.Count ? Math.Min(list[index], Missions[index].target) : 0;
        }

        public bool IsComplete(int index) => GetProgress(index) >= Missions[index].target;

        public bool IsClaimed(int index)
        {
            var list = _progress.Data.weeklyMissionClaimed;
            return index >= 0 && index < list.Count && list[index];
        }

        /// <summary>Objectif atteint, recompense pas encore reclamee.</summary>
        public bool HasPendingClaim(int index) => IsComplete(index) && !IsClaimed(index);

        public WeeklyMissionData Mission(int index) => Missions[index];

        // ---------------------------------------------------------------
        // Logique
        // ---------------------------------------------------------------

        /// <summary>Appelee par GameManager a chaque niveau reussi.</summary>
        public void NotifyLevelCompleted(PuzzleData puzzle)
        {
            EnsureWeek();
            var d = _progress.Data;
            bool hasDnaLinks = puzzle?.dnaLinks != null && puzzle.dnaLinks.Length > 0;
            bool changed = false;

            for (int i = 0; i < Missions.Count; i++)
            {
                if (d.weeklyMissionClaimed[i] || d.weeklyMissionProgress[i] >= Missions[i].target)
                    continue;

                bool counts = Missions[i].kind == WeeklyMissionKind.LevelsCompleted ||
                              (Missions[i].kind == WeeklyMissionKind.LevelsWithDnaLinks && hasDnaLinks);
                if (!counts) continue;

                d.weeklyMissionProgress[i]++;
                changed = true;
                if (d.weeklyMissionProgress[i] >= Missions[i].target)
                {
                    _progress.Save.Save();
                    MissionCompleted?.Invoke(i);
                }
            }

            if (changed) _progress.Save.Save();
        }

        /// <summary>Recupere la recompense d'une mission terminee (une seule fois).</summary>
        public bool Claim(int index)
        {
            if (index < 0 || index >= Missions.Count || !HasPendingClaim(index)) return false;
            EnsureWeek();
            var d = _progress.Data;
            var reward = Missions[index].reward;

            switch (reward.kind)
            {
                case WeeklyRewardKind.ResearchPoints:
                    _progress.AddResearchPoints(reward.rpAmount);
                    d.weeklyMissionRpTotal += reward.rpAmount;
                    break;
                case WeeklyRewardKind.Theme:
                    if (_unlockTheme == null || !_unlockTheme(reward.themeId))
                        return false; // theme inconnu : pas de reclamation consommee
                    break;
            }

            d.weeklyMissionClaimed[index] = true;
            d.weeklyMissionsCompletedTotal++;

            // "Meilleure semaine" : max de missions completees sur une meme semaine.
            int completedThisWeek = 0;
            for (int i = 0; i < Missions.Count; i++)
                if (d.weeklyMissionClaimed[i]) completedThisWeek++;
            if (completedThisWeek > d.weeklyMissionBestWeek)
                d.weeklyMissionBestWeek = completedThisWeek;

            _progress.Save.Save();
            return true;
        }

        // ---------------------------------------------------------------
        // Debug (menu Debug uniquement)
        // ---------------------------------------------------------------

        /// <summary>Complète instantanément une mission (index, ou la 1re si -1).</summary>
        public void DebugCompleteMission(int index = -1)
        {
            EnsureWeek();
            var d = _progress.Data;
            int i = index >= 0 ? index : 0;
            if (i >= Missions.Count || d.weeklyMissionClaimed[i]) return;
            d.weeklyMissionProgress[i] = Missions[i].target;
            _progress.Save.Save();
            MissionCompleted?.Invoke(i);
        }

        /// <summary>Complète toutes les missions non encore reclamees.</summary>
        public void DebugCompleteAll()
        {
            EnsureWeek();
            var d = _progress.Data;
            for (int i = 0; i < Missions.Count; i++)
            {
                if (d.weeklyMissionClaimed[i]) continue;
                d.weeklyMissionProgress[i] = Missions[i].target;
                MissionCompleted?.Invoke(i);
            }
            _progress.Save.Save();
        }

        /// <summary>Decale la date de semaine : le prochain EnsureWeek regenere.</summary>
        public void DebugResetWeek()
        {
            _progress.Data.weeklyMissionsWeekStart =
                WeekStart().AddDays(-7).ToString("yyyy-MM-dd");
            EnsureWeek();
        }

        /// <summary>Ajoute +10 de progression a chaque mission incomplete.</summary>
        public void DebugAddProgress()
        {
            EnsureWeek();
            var d = _progress.Data;
            for (int i = 0; i < Missions.Count; i++)
                if (!d.weeklyMissionClaimed[i])
                    d.weeklyMissionProgress[i] = Math.Min(
                        d.weeklyMissionProgress[i] + 10, Missions[i].target);
            _progress.Save.Save();
        }
    }
}
