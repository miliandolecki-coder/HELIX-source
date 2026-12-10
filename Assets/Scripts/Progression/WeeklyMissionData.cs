using System.Collections.Generic;

namespace BioDoku.Progression
{
    /// <summary>Type de recompense de mission (extensible : Theme, Cosmetique...).</summary>
    public enum WeeklyRewardKind
    {
        /// <summary>Research Points.</summary>
        ResearchPoints,

        /// <summary>Theme cosmetique deverrouille (id ThemeData).</summary>
        Theme,
    }

    /// <summary>Recompense d'une mission hebdomadaire.</summary>
    public sealed class WeeklyRewardData
    {
        public WeeklyRewardKind kind;

        /// <summary>Montant RP (kind = ResearchPoints).</summary>
        public int rpAmount;

        /// <summary>Id du theme a debloquer (kind = Theme).</summary>
        public string themeId;

        /// <summary>Libelle court pour l'UI (ex. "+500 RP", "Thème CRYOGÉNIE").</summary>
        public string Label => kind == WeeklyRewardKind.Theme
            ? $"Thème {themeId?.ToUpperInvariant()}"
            : $"+{rpAmount} RP";
    }

    /// <summary>Regle de progression d'une mission (extensible : ARN, Mutation, CRISPR...).</summary>
    public enum WeeklyMissionKind
    {
        /// <summary>Chaque niveau termine compte (replays inclus).</summary>
        LevelsCompleted,

        /// <summary>Niveaux termines contenant au moins une liaison ADN.</summary>
        LevelsWithDnaLinks,
    }

    /// <summary>Definition d'une mission hebdomadaire.</summary>
    public sealed class WeeklyMissionData
    {
        public string id;
        public string title;
        public string description;
        public WeeklyMissionKind kind;
        public int target;
        public WeeklyRewardData reward;
    }
}
