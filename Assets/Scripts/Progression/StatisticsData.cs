using System;

namespace BioDoku.Progression
{
    /// <summary>
    /// Compteurs de statistiques persistants (serialises dans PlayerProgressData).
    /// Les valeurs "metier" (niveaux termines, temps de jeu, record) restent
    /// dans PlayerProgressData ; ici on ne garde que les compteurs de gameplay.
    /// </summary>
    [Serializable]
    public class StatisticsData
    {
        /// <summary>Puzzles dont la solution a ete trouvee (victoires).</summary>
        public int puzzlesSolved;

        /// <summary>Soumissions "Sequence ADN invalide" (defaites).</summary>
        public int totalFailures;

        /// <summary>Puzzles reellement generes (cache miss de LevelManager).</summary>
        public int puzzlesGenerated;

        /// <summary>Liaisons ADN resolues (somme des liens des puzzles gagnes).</summary>
        public int dnaLinksResolved;

        /// <summary>Record de victoires consecutives sans echec.</summary>
        public int bestWinStreak;

        /// <summary>Serie de victoires en cours (remise a zero sur echec).</summary>
        public int currentWinStreak;

        /// <summary>Rejouages / redemarrages de niveau.</summary>
        public int levelRestarts;

        /// <summary>Niveaux de difficulte Expert reussis.</summary>
        public int expertLevelsCompleted;

        /// <summary>Recompenses quotidiennes recuperees (compteur).</summary>
        public int dailyRewardsClaimed;

        /// <summary>Plus longue serie de connexions quotidiennes.</summary>
        public int bestLoginStreak;

        /// <summary>Defis quotidiens termines et recompenses.</summary>
        public int dailyChallengesCompleted;

        /// <summary>Meilleure serie de defis quotidiens consecutifs.</summary>
        public int dailyChallengeBestStreak;
    }
}
