using UnityEngine;
using UnityEngine.UI;

namespace BioDoku.UI
{
    /// <summary>
    /// Theme visuel central : palette "laboratoire ADN futuriste", sprites
    /// et polices du UI pack. Charge une fois depuis Resources/UI/UITheme.
    /// Tous les ecrans puisent leurs couleurs et styles ici — modifier
    /// l'asset suffit a re-theme l'ensemble du jeu.
    /// </summary>
    public class UITheme : ScriptableObject
    {
        private const string ResourcePath = "UI/UITheme";
        private static UITheme _instance;

        public static UITheme Instance
        {
            get
            {
                if (_instance == null)
                    _instance = Resources.Load<UITheme>(ResourcePath);
                return _instance;
            }
        }

        // ---------------------------------------------------------------
        // Palette — direction artistique "laboratoire ADN futuriste"
        // ---------------------------------------------------------------

        [Header("Palette")]
        public Color background = Hex("#09111F");
        public Color panelBackground = Hex("#0E1B33", 0.92f);
        public Color panelBorder = Hex("#33D6FF", 0.35f);
        public Color primary = Hex("#33D6FF");      // bleu ADN
        public Color secondary = Hex("#B05CFF");    // violet
        public Color accent = Hex("#00FFA1");       // vert ADN
        public Color textPrimary = Hex("#E8F4FF");
        public Color textSecondary = Hex("#8FA3C8");
        public Color danger = Hex("#FF5C7A");
        public Color gold = Hex("#FFC94D");

        [Header("Cellules de la grille")]
        public Color cellGiven = Hex("#243862");       // fond des donnees
        public Color cellEditable = Hex("#12203C");    // fond des cases a remplir
        public Color cellGivenText = Hex("#33D6FF");   // lettre des donnees
        public Color cellInputText = Hex("#E8F4FF");   // lettre des saisies

        [Header("Sprites (UI pack)")]
        public Sprite buttonPrimary;    // Blue gradient
        public Sprite buttonSecondary;  // Blue outline gradient
        public Sprite buttonAccent;     // Green gradient
        public Sprite buttonDanger;     // Red gradient
        public Sprite circleDecoration; // Gradient circle

        [Header("Polices (UI pack)")]
        public Font titleFont;   // ProductSans
        public Font bodyFont;    // Roboto

        // ---------------------------------------------------------------
        // Acces avec fallbacks (le jeu reste fonctionnel sans l'asset)
        // ---------------------------------------------------------------

        public Font TitleFont => titleFont != null ? titleFont : View.UiFactory.GetFont();
        public Font BodyFont => bodyFont != null ? bodyFont : View.UiFactory.GetFont();

        public Sprite ButtonSpriteFor(ButtonRole role)
        {
            switch (role)
            {
                case ButtonRole.Primary:   return buttonPrimary != null ? buttonPrimary : buttonAccent;
                case ButtonRole.Secondary: return buttonSecondary != null ? buttonSecondary : buttonPrimary;
                case ButtonRole.Accent:    return buttonAccent != null ? buttonAccent : buttonPrimary;
                case ButtonRole.Danger:    return buttonDanger != null ? buttonDanger : buttonPrimary;
                default:                   return buttonPrimary;
            }
        }

        public enum ButtonRole { Primary, Secondary, Accent, Danger }

        private static Color Hex(string hex, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            c.a = alpha;
            return c;
        }
    }
}
