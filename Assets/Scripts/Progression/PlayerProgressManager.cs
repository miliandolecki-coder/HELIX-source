using System;
using BioDoku.Core;
using BioDoku.Data;
using BioDoku.Managers;
using UnityEngine;

namespace BioDoku.Progression
{
    /// <summary>
    /// Façade unique de la progression joueur : points, statistiques,
    /// chapitres, succes, temps de jeu. Persiste via SaveManager (JSON existant).
    ///
    /// Point d'extension pour les futurs systemes : arbre de recherche,
    /// laboratoire, codex, badges — chacun pourra ecouter AchievementUnlocked
    /// ou interroger cette classe sans modifier le gameplay.
    /// </summary>
    public sealed class PlayerProgressManager
    {
        public SaveManager Save { get; }
        public ChapterManager Chapters { get; }
        public RewardSystem Rewards { get; }
        public AchievementManager Achievements { get; }

        /// <summary>Recompense du dernier niveau termine (pour l'ecran de victoire).</summary>
        public int LastReward { get; private set; }

        /// <summary>Leve pour chaque succes nouvellement debloque (popup UI).</summary>
        public event Action<AchievementDefinition> AchievementUnlocked;

        /// <summary>Leve a chaque defaite enregistree (ecoute par EnergyManager).</summary>
        public event Action LevelFailed;

        public PlayerProgressManager(SaveManager save, ChapterManager chapters, RewardSystem rewards, AchievementManager achievements)
        {
            Save = save;
            Chapters = chapters;
            Rewards = rewards;
            Achievements = achievements;
        }

        public PlayerProgressData Data => Save.Data;

        public int ResearchPoints => Data.researchPoints;
        public int CompletedCount => Data.completedCount;
        public int HighestLevelIndex => Data.highestLevelIndex;

        /// <summary>
        /// Regle de deblocage des niveaux (index 0-based) :
        /// niveau 0 toujours libre ; niveau i libre si i-1 est termine,
        /// soit i <= completedCount (progression = prefixe contigu).
        /// Source unique de verite, partagee avec GameManager.
        /// </summary>
        public bool IsLevelUnlocked(int levelIndex)
            => levelIndex >= 0 && (levelIndex == 0 || levelIndex <= Data.completedCount);

        /// <summary>
        /// Appele par GameManager quand un niveau est reussi.
        /// Met a jour : niveaux termines, record, RP, statistiques, succes.
        /// </summary>
        public void RecordLevelCompleted(int levelIndex, PuzzleData puzzle)
        {
            Save.MarkCompleted(levelIndex);

            if (levelIndex > Data.highestLevelIndex)
                Data.highestLevelIndex = levelIndex;

            LastReward = Rewards.Calculate(puzzle, levelIndex + 1);
            Data.researchPoints += LastReward;

            // ---- Statistiques ----
            var stats = Data.stats;
            stats.puzzlesSolved++;
            stats.dnaLinksResolved += puzzle.dnaLinks != null ? puzzle.dnaLinks.Length : 0;
            stats.currentWinStreak++;
            if (stats.currentWinStreak > stats.bestWinStreak)
                stats.bestWinStreak = stats.currentWinStreak;
            if (DifficultyManager.IsExpertLevel(levelIndex + 1))
                stats.expertLevelsCompleted++;

            int rnaChapter = Chapters.IndexOfLevel(levelIndex + 1);
            if (rnaChapter >= 0 && Chapters[rnaChapter].rnaMode)
                Data.rnaLevelsCompleted++;

            Save.Save();

            // ---- Succès : evaluation + notification ----
            RaiseAchievements();
        }

        /// <summary>
        /// Appele quand le joueur soumet une solution invalide
        /// ("Sequence ADN invalide"). Compte l'echec et casse la serie.
        /// </summary>
        public void RecordFailure()
        {
            Data.stats.totalFailures++;
            Data.stats.currentWinStreak = 0;
            LevelFailed?.Invoke();
            Save.Save();
        }

        /// <summary>Rejouage / redemarrage d'un niveau (bouton Rejouer ou Recommencer).</summary>
        public void RecordLevelRestart()
        {
            Data.stats.levelRestarts++;
            Save.Save();
        }

        /// <summary>Puzzle reellement genere (cache miss). Appele par LevelManager.</summary>
        public void RecordPuzzleGenerated()
        {
            Data.stats.puzzlesGenerated++;
            // Pas de Save() ici : le FlushStats periodique et les sauvegardes
            // existantes (StartLevel, victoires) persistent deja ce compteur.
        }

        /// <summary>
        /// Re-evalue tous les succes (ex. au lancement pour recuperer les
        /// succes acquis avant l'introduction du systeme).
        /// </summary>
        public void RefreshAchievements() => RaiseAchievements();

        private void RaiseAchievements()
        {
            var fresh = Achievements.Evaluate(Data);
            if (fresh.Count == 0) return;
            Save.Save();
            foreach (var def in fresh)
                AchievementUnlocked?.Invoke(def);
        }

        /// <summary>Cumul du temps de jeu (appele chaque frame en etat Playing).</summary>
        public void AddPlaySeconds(double seconds)
        {
            if (seconds > 0) Data.totalPlaySeconds += seconds;
        }

        /// <summary>Persiste les statistiques courantes (temps de jeu).</summary>
        public void FlushStats() => Save.Save();

        // ---------------------------------------------------------------
        // Actions debug (appellees par les boutons de debug de MenuManager)
        // ---------------------------------------------------------------

        public void AddResearchPoints(int amount)
        {
            Data.researchPoints += amount;
            Save.Save();
        }

        /// <summary>Depense des Research Points (boutique cosmetique). Retourne false si solde insuffisant.</summary>
        public bool TrySpendResearchPoints(int amount)
        {
            if (amount < 0 || Data.researchPoints < amount) return false;
            Data.researchPoints -= amount;
            Save.Save();
            return true;
        }

        public void UnlockAllLevels()
        {
            Data.completedCount = 100000;
            Data.highestLevelIndex = 99999;
            Save.Save();
        }

        public void UnlockAllChapters()
        {
            Data.unlockedChapterCount = 999;
            Save.Save();
        }

        /// <summary>Debloque tous les succes et notifie l'UI.</summary>
        public void UnlockAllAchievements()
        {
            Achievements.UnlockAll(Data);
            Save.Save();
            foreach (var def in Achievements.All)
                AchievementUnlocked?.Invoke(def);
        }

        /// <summary>Remet tous les succes a l'etat verrouille.</summary>
        public void ResetAchievements()
        {
            Achievements.ResetAll(Data);
            Save.Save();
        }

        /// <summary>Remet tous les compteurs de statistiques a zero.</summary>
        public void ResetStatistics()
        {
            Data.stats = new StatisticsData();
            Save.Save();
        }

        /// <summary>Ajoute des statistiques de test (debug).</summary>
        public void AddTestStatistics()
        {
            var s = Data.stats;
            s.puzzlesSolved += 5;
            s.totalFailures += 3;
            s.puzzlesGenerated += 10;
            s.dnaLinksResolved += 7;
            s.currentWinStreak += 4;
            s.levelRestarts += 2;
            if (s.currentWinStreak > s.bestWinStreak) s.bestWinStreak = s.currentWinStreak;
            if (DifficultyManager.IsExpertLevel(Data.currentLevelIndex + 1))
                s.expertLevelsCompleted++;
            Save.Save();
        }

        /// <summary>Efface toute la progression et repart de zero.</summary>
        public void ResetProgress()
        {
            Save.Reset();
            LastReward = 0;
        }
    }
}
