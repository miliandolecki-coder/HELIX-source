using UnityEngine;

namespace BioDoku.Shop
{
    /// <summary>
    /// Definition cosmetique d'un theme de boutique : nom, description,
    /// prix en Research Points et 4 couleurs signature.
    /// L'etat possede/equipe n'est PAS stocke ici (donnée partagee) :
    /// il vit dans PlayerProgressData (ownedThemeIds / equippedThemeId).
    /// </summary>
    public class ThemeData : ScriptableObject
    {
        public string id = "theme";
        public string displayName = "Theme";
        [TextArea(2, 4)] public string description = string.Empty;
        public int price;

        [Header("Couleurs signature")]
        public Color primaryColor = Color.white;
        public Color secondaryColor = Color.gray;
        public Color accentColor = Color.cyan;
        public Color backgroundColor = Color.black;

        public bool IsFree => price <= 0;

        private static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        /// <summary>
        /// Injecte la palette du theme dans l'UITheme actif : les 4 couleurs
        /// signature pilotent toute la derive (panneaux, textes, cellules).
        /// </summary>
        public void ApplyTo(UI.UITheme t)
        {
            if (t == null) return;

            t.background = backgroundColor;
            t.panelBackground = Color.Lerp(backgroundColor, Color.white, 0.05f);
            t.panelBackground.a = 0.92f;
            t.panelBorder = WithAlpha(primaryColor, 0.35f);
            t.primary = primaryColor;
            t.secondary = secondaryColor;
            t.accent = accentColor;

            // Textes derives du fond : garantis lisibles sur n'importe quel theme.
            t.textPrimary = Color.Lerp(backgroundColor, Color.white, 0.90f);
            t.textSecondary = Color.Lerp(backgroundColor, Color.white, 0.55f);

            // Cellules de la grille : teintees par le theme.
            t.cellGiven = Color.Lerp(backgroundColor, primaryColor, 0.30f);
            t.cellEditable = Color.Lerp(backgroundColor, Color.white, 0.05f);
            t.cellGivenText = primaryColor;
            t.cellInputText = t.textPrimary;
        }
    }
}
