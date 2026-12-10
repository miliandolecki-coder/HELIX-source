namespace BioDoku.Core
{
    /// <summary>Profil de difficulte associe a un niveau (1-based).</summary>
    public readonly struct DifficultyProfile
    {
        public readonly int Level;
        public readonly int RemovedCells;
        public readonly int GivensCount;
        public readonly int LinkCount;
        public readonly string Label;

        public DifficultyProfile(int level, int removedCells, int givensCount, int linkCount, string label)
        {
            Level = level;
            RemovedCells = removedCells;
            GivensCount = givensCount;
            LinkCount = linkCount;
            Label = label;
        }
    }

    /// <summary>
    /// Difficulté = f(niveau). Toutes les constantes de la progression sont
    /// ici : modifier la courbe = modifier cette classe uniquement.
    ///
    /// Cible pour une grille 4x4 (16 cases, 4 symboles) :
    ///   niveaux  1-10 : 12-13 cases donnees (3-4 retirees)  -> Facile
    ///   niveaux 11-20 :  9-10 cases donnees (6-7 retirees)  -> Moyen
    ///   niveaux 21-50 :  6-8 cases donnees (8-10 retirees) -> Difficile
    ///   niveaux 50+   :  5-6 cases donnees (10-11 retirees)-> Expert
    /// Le generateur peut retirer moins de cases que la cible si l'unicite
    /// de la solution devient impossible : RemovedCells est un maximum.
    /// </summary>
    public static class DifficultyManager
    {
        public const int GridSize = 4;
        public const int SymbolCount = 4;
        public const int TotalCells = GridSize * GridSize;

        /// <summary>Minimum de cases donnees : en dessous, l'unicite est quasi impossible a garantir.</summary>
        public const int MinGivens = 5;

        /// <summary>Maximum de cases retirables = TotalCells - MinGivens.</summary>
        public const int MaxRemoved = TotalCells - MinGivens;

        /// <summary>Nombre de cases a retirer pour un niveau donne (1-based).</summary>
        public static int RemovedCellsForLevel(int level)
        {
            int removed;
            if (level <= 10)
                removed = 3 + (level - 1) / 5;          // 3 -> 4  (13 -> 12 donnees)
            else if (level <= 20)
                removed = 6 + (level - 11) / 5;        // 6 -> 7  (10 ->  9 donnees)
            else if (level <= 50)
                removed = 8 + (level - 21) / 10;       // 8 -> 10 (8 ->  6 donnees)
            else
                removed = 10 + (level - 51) / 20;      // 10 -> 12 (plafonne a MaxRemoved)

            if (removed > MaxRemoved) removed = MaxRemoved;
            return removed;
        }

        /// <summary>
        /// Nombre de liaisons ADN pour un niveau :
        ///   1-20 : 0 | 21-50 : 1 | 51-100 : 2-3 | 100+ : 3-6 (progressif).
        /// </summary>
        public static int LinksForLevel(int level)
        {
            if (level <= 20) return 0;
            if (level <= 50) return 1;
            if (level <= 100) return 2 + (level - 51) / 34;   // 2 -> 3
            return System.Math.Min(3 + (level - 100) / 50, 6); // 3 -> 6
        }

        /// <summary>Nombre maximal de liaisons ADN par puzzle (garde-fou 4x4).</summary>
        public const int MaxLinks = 6;

        public static DifficultyProfile ForLevel(int level)
        {
            if (level < 1) level = 1;
            int removed = RemovedCellsForLevel(level);
            int givens = TotalCells - removed;
            int links = LinksForLevel(level);
            if (links > MaxLinks) links = MaxLinks;
            return new DifficultyProfile(level, removed, givens, links, LabelFor(removed));
        }

        /// <summary>Vrai si le niveau appartient a la bande "Expert" (cases retirees >= 11).</summary>
        public static bool IsExpertLevel(int level) => RemovedCellsForLevel(level) > 10;

        private static string LabelFor(int removed)
        {
            if (removed <= 4) return "Facile";
            if (removed <= 7) return "Moyen";
            if (removed <= 10) return "Difficile";
            return "Expert";
        }
    }
}
