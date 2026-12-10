namespace BioDoku.Progression
{
    /// <summary>
    /// Statistiques du joueur, calculees depuis PlayerProgressData.
    /// Classe statique pure : pas d'etat, facile a etendre (succes, etc.).
    /// </summary>
    public static class StatisticsManager
    {
        /// <summary>Nombre total de niveaux termines.</summary>
        public static int LevelsCompleted(PlayerProgressData data) => data.completedCount;

        /// <summary>Temps de jeu total en secondes.</summary>
        public static double TotalPlaySeconds(PlayerProgressData data) => data.totalPlaySeconds;

        /// <summary>Meilleur niveau atteint (1-based ; 0 si aucun).</summary>
        public static int HighestLevelReached(PlayerProgressData data)
            => data.highestLevelIndex + 1;

        /// <summary>
        /// Pourcentage de progression dans le chapitre courant
        /// (0-100). 100 si tous les chapitres definis sont termines.
        /// </summary>
        public static float ProgressPercent(PlayerProgressData data, ChapterManager chapters)
        {
            if (data == null || chapters == null || chapters.Count == 0) return 0f;

            int chapterIndex = chapters.IndexOfLevel(HighestLevelReached(data));
            if (chapterIndex < 0) chapterIndex = chapters.Count - 1;

            int size = chapters.ChapterSize(chapterIndex);
            if (size <= 0) return 100f;

            int done = chapters.LevelsCompletedIn(chapterIndex, data);
            return MathfClamp(done * 100f / size);
        }

        /// <summary>Taux de reussite = puzzles resolus / (resolus + echecs). 0 si aucun essai.</summary>
        public static float SuccessRate(PlayerProgressData data)
        {
            int attempts = data.stats.puzzlesSolved + data.stats.totalFailures;
            return attempts == 0 ? 0f : (float)data.stats.puzzlesSolved / attempts;
        }

        /// <summary>Temps de jeu moyen par puzzle resolu (secondes).</summary>
        public static double AverageSecondsPerPuzzle(PlayerProgressData data)
            => data.stats.puzzlesSolved > 0
                ? data.totalPlaySeconds / data.stats.puzzlesSolved
                : 0.0;

        private static float MathfClamp(float v) => v < 0f ? 0f : v > 100f ? 100f : v;
    }
}
