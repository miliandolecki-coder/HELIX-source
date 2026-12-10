namespace BioDoku.Progression
{
    /// <summary>
    /// Type de defi quotidien. Extensible : les futurs defis (ARN, Mutation,
    /// Expert...) ajouteront leurs propres kinds et regles de progression.
    /// </summary>
    public enum DailyChallengeKind
    {
        /// <summary>Compléter des niveaux jamais terminés auparavant.</summary>
        NewLevels,
    }

    /// <summary>
    /// Definition d'un defi quotidien (actif ou a venir). Actuellement un
    /// defii unique par jour ; la liste dans DailyChallengeManager est
    /// concue pour accueillir plusieurs defis simultanes.
    /// </summary>
    public sealed class DailyChallengeData
    {
        /// <summary>Identifiant stable (ex. "adn_new_levels").</summary>
        public string id;

        /// <summary>Titre affiche (ex. "Defi ADN du jour").</summary>
        public string title;

        /// <summary>Description courte de l'objectif.</summary>
        public string description;

        /// <summary>Regle de progression du defi.</summary>
        public DailyChallengeKind kind;

        /// <summary>Objectif a atteindre (ex. 10 niveaux).</summary>
        public int target;

        /// <summary>Recompense en Research Points, une seule fois par jour.</summary>
        public int rewardRp;
    }
}
