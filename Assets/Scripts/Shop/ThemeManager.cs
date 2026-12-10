using System;
using System.Collections.Generic;
using BioDoku.Progression;
using BioDoku.UI;
using UnityEngine;

namespace BioDoku.Shop
{
    /// <summary>
    /// Boutique cosmetique : catalogue de themes, achat en Research Points,
    /// equipement. Purement visuel — aucune donnee de gameplay n'est touchee.
    ///
    /// Les ThemeData sont crees en code (CreateInstance) : pas besoin d'assets
    /// supplementaires, le catalogue est versionne avec le code.
    /// ThemeChanged notifie l'UI pour re-teinter l'ensemble des ecrans.
    /// </summary>
    public sealed class ThemeManager
    {
        private const string DefaultThemeId = "helix";

        private readonly PlayerProgressManager _progress;
        private readonly List<ThemeData> _themes = new List<ThemeData>();

        /// <summary>Catalogue complet (ordre d'affichage en boutique).</summary>
        public IReadOnlyList<ThemeData> Themes => _themes;

        /// <summary>Theme actuellement equipe.</summary>
        public ThemeData Equipped { get; private set; }

        /// <summary>Leve quand un theme est equipe : l'UI doit se re-teinter.</summary>
        public event Action ThemeChanged;

        public ThemeManager(PlayerProgressManager progress)
        {
            _progress = progress;
            BuildCatalog();
            EnsureFreeThemeOwned();

            // Restaure le theme sauvegarde (ou le defaut si inconnu).
            Equipped = Find(_progress.Data.equippedThemeId) ?? _themes[0];
            ApplyToUI(Equipped); // silencieux : l'UI n'existe pas encore au boot
        }

        // ---------------------------------------------------------------
        // Catalogue
        // ---------------------------------------------------------------

        private void BuildCatalog()
        {
            Add("helix", "HELIX", "Le theme signature : laboratoire ADN futuriste.", 0,
                Hex("#33D6FF"), Hex("#B05CFF"), Hex("#00FFA1"), Hex("#09111F"));

            Add("cyberpunk", "CYBERPUNK", "Neon rose et bleu electrique. Pour les esprits rebelles du genome.", 1000,
                Hex("#FF2E88"), Hex("#9D4DFF"), Hex("#00E5FF"), Hex("#0B0714"));

            Add("ogm", "OGM", "Vert neon sur noir. L'experience organique authentique.", 2500,
                Hex("#7CFF3A"), Hex("#1E6B1E"), Hex("#B6FF5C"), Hex("#050805"));

            Add("cryogenie", "CRYOGENIE", "Blanc et bleu glace. Froid, pur, mineral.", 5000,
                Hex("#F4FAFF"), Hex("#9AD7FF"), Hex("#6FF7FF"), Hex("#0A1420"));

            Add("espace", "ESPACE", "Violet cosmique et or stellaire. Le genome en orbite.", 7000,
                Hex("#B98CFF"), Hex("#5B3DF0"), Hex("#FFD166"), Hex("#070512"));

            Add("ocean", "OCEAN PROFOND", "Bleu abyssal et turquoise bioluminescent.", 7000,
                Hex("#2EC4B6"), Hex("#1B6CA8"), Hex("#9BF6FF"), Hex("#03121E"));

            Add("volcanique", "VOLCANIQUE", "Rouge magma et ambre brulant. Energie pure.", 8000,
                Hex("#FF6B35"), Hex("#B3261E"), Hex("#FFC53D"), Hex("#120404"));

            Add("quantique", "LABORATOIRE QUANTIQUE", "Vert supercondensateur et cyan quantique.", 10000,
                Hex("#00FFA1"), Hex("#0E7C7B"), Hex("#7DF9FF"), Hex("#03120F"));

            Add("neonviolet", "NEON VIOLET", "Magenta electrique sur fond nuit. Pour genomes mutés.", 12000,
                Hex("#FF4DFF"), Hex("#7A1FA2"), Hex("#B8FF00"), Hex("#0D0413"));

            Add("foret", "FORET BIOLUMINESCENTE", "Vert foret et lueurs organiques. ADN sauvage.", 15000,
                Hex("#7CFF3A"), Hex("#14532D"), Hex("#D9FF6B"), Hex("#04140A"));

            Add("station", "STATION SPATIALE", "Blanc spatial et orange industriel. Genomes en orbite basse.", 18000,
                Hex("#E8F1FF"), Hex("#5C7CFA"), Hex("#FF8C42"), Hex("#0A0E1A"));

            Add("crispr", "CENTRE CRISPR", "Rouge editing et vert correction. Precision chirurgicale.", 25000,
                Hex("#FF3B4E"), Hex("#1E3A8A"), Hex("#4ADE80"), Hex("#0A0F14"));
        }

        private void Add(string id, string name, string desc, int price,
            Color primary, Color secondary, Color accent, Color background)
        {
            var t = ScriptableObject.CreateInstance<ThemeData>();
            t.hideFlags = HideFlags.HideAndDontSave;
            t.id = id;
            t.displayName = name;
            t.description = desc;
            t.price = price;
            t.primaryColor = primary;
            t.secondaryColor = secondary;
            t.accentColor = accent;
            t.backgroundColor = background;
            _themes.Add(t);
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        // ---------------------------------------------------------------
        // Etat possede / equipe
        // ---------------------------------------------------------------

        public ThemeData Find(string id)
        {
            for (int i = 0; i < _themes.Count; i++)
                if (_themes[i].id == id) return _themes[i];
            return null;
        }

        public bool IsOwned(ThemeData t)
            => t != null && (t.IsFree || _progress.Data.ownedThemeIds.Contains(t.id));

        /// <summary>Achete un theme si le solde suffit. Retourne true si possede ensuite.</summary>
        public bool Buy(ThemeData t)
        {
            if (t == null || IsOwned(t)) return t != null && IsOwned(t);
            if (!_progress.TrySpendResearchPoints(t.price)) return false;

            _progress.Data.ownedThemeIds.Add(t.id);
            SaveAndNotify();
            return true;
        }

        /// <summary>Equipe un theme possede. Retourne false si non possede.</summary>
        public bool Equip(ThemeData t)
        {
            if (t == null || !IsOwned(t)) return false;
            if (Equipped == t) return true;

            Equipped = t;
            _progress.Data.equippedThemeId = t.id;
            ApplyToUI(t);
            SaveAndNotify();
            return true;
        }

        /// <summary>
        /// Debloque un theme sans paiement (recompense mission, succession...).
        /// Retourne false si l'id est inconnu. Ne change pas le theme equipe.
        /// </summary>
        public bool UnlockTheme(string id)
        {
            var t = Find(id);
            if (t == null) return false;
            if (!IsOwned(t))
            {
                _progress.Data.ownedThemeIds.Add(t.id);
                SaveAndNotify();
            }
            return true;
        }

        // ---------------------------------------------------------------
        // Application + persistance
        // ---------------------------------------------------------------

        private void ApplyToUI(ThemeData t) => t.ApplyTo(UITheme.Instance);

        private void SaveAndNotify()
        {
            _progress.Save.Save();
            ThemeChanged?.Invoke();
        }

        private void EnsureFreeThemeOwned()
        {
            foreach (var t in _themes)
                if (t.IsFree && !_progress.Data.ownedThemeIds.Contains(t.id))
                    _progress.Data.ownedThemeIds.Add(t.id);
        }

        // ---------------------------------------------------------------
        // Debug
        // ---------------------------------------------------------------

        /// <summary>Debug : possede tous les themes (gratuitement).</summary>
        public void DebugUnlockAllThemes()
        {
            foreach (var t in _themes)
                if (!_progress.Data.ownedThemeIds.Contains(t.id))
                    _progress.Data.ownedThemeIds.Add(t.id);
            SaveAndNotify();
        }

        /// <summary>Debug : remet la progression boutique a zero (theme par defaut equipe).</summary>
        public void DebugResetThemes()
        {
            _progress.Data.ownedThemeIds.Clear();
            EnsureFreeThemeOwned();
            Equipped = _themes[0];
            _progress.Data.equippedThemeId = DefaultThemeId;
            ApplyToUI(Equipped);
            SaveAndNotify();
        }
    }
}
