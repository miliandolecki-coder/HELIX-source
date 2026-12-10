namespace BioDoku.Audio
{
    /// <summary>
    /// Identifiants des effets sonores. Le mapping clip + gain est
    /// serialise dans Resources/Audio/AudioDatabase.asset — pour changer
    /// un son, editer l'asset, aucun code a toucher.
    /// </summary>
    public enum SfxId
    {
        /// <summary>Clic generique des boutons.</summary>
        UiClick,
        /// <summary>Bip discret : navigation (precedent/suivant/retour).</summary>
        Navigate,
        /// <summary>Blip electronique : choix d'une base A/T/C/G.</summary>
        BaseSelect,
        /// <summary>Whoosh leger : ouverture d'une fenetre/popup.</summary>
        WindowOpen,
        /// <summary>Whoosh leger : fermeture d'une fenetre/popup.</summary>
        WindowClose,
        /// <summary>Son positif : mot de passe debug correct.</summary>
        Positive,
        /// <summary>Erreur discrete : mot de passe incorrect.</summary>
        ErrorSoft,
        /// <summary>Son technologique : ouverture du panneau debug.</summary>
        TechOpen,
        /// <summary>Negatif doux : puzzle incorrect (pas agressif).</summary>
        PuzzleFail,
        /// <summary>Validation : puzzle reussi.</summary>
        PuzzleSuccess,
        /// <summary>Petite recompense : creditee apres la victoire.</summary>
        RewardSmall,
        /// <summary>Recompense speciale : succes debloque.</summary>
        Achievement,
        /// <summary>Recompense premium : chapitre debloque.</summary>
        ChapterPremium,
    }
}
