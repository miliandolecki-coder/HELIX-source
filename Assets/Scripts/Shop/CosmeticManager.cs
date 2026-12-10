using System;
using System.Collections.Generic;
using BioDoku.Progression;
using UnityEngine;

namespace BioDoku.Shop
{
    /// <summary>Item cosmétique de boutique : effet (victoires/succès) ou apparence de bases.</summary>
    public sealed class CosmeticItem
    {
        public string id;
        public string displayName;
        public string description;
        public int price;
        public bool isEffect;
        public Color color = Color.white;
        public bool IsFree => price <= 0;
    }

    /// <summary>
    /// Boutique cosmétique : effets et apparences achetés en Research Points.
    /// Etat persistant dans PlayerProgressData (ownedEffectIds/equippedEffectId,
    /// ownedStyleIds/equippedStyleId). L'apparence active pilote le fontStyle
    /// des libelles de bases via <see cref="LabelFontStyle"/> (lu par Cell).
    /// </summary>
    public sealed class CosmeticManager
    {
        public const string DefaultStyleId = "classique";

        private readonly PlayerProgressManager _progress;
        private readonly List<CosmeticItem> _items = new List<CosmeticItem>();

        public IReadOnlyList<CosmeticItem> Items => _items;

        /// <summary>Leve quand un objet est acheté/équippé (UI à rafraîchir).</summary>
        public event Action Changed;

        /// <summary>FontStyle appliqué aux libelles A/U/C/G (mis à jour à l'équipement).</summary>
        public static FontStyle LabelFontStyle = FontStyle.Normal;

        public CosmeticManager(PlayerProgressManager progress)
        {
            _progress = progress;
            BuildCatalog();
            var d = _progress.Data;
            if (string.IsNullOrEmpty(d.equippedStyleId)) d.equippedStyleId = DefaultStyleId;
            ApplyStyleFont();
        }

        // ---------------------------------------------------------------
        // Catalogue
        // ---------------------------------------------------------------

        private void BuildCatalog()
        {
            // ---- Effets : utilisés lors des victoires, succès et récompenses ----
            Fx("fx-adn", "Effet ADN Bleu", "Double hélice bleue lumineuse sur les victoires.", 800, "#33D6FF");
            Fx("fx-arn", "Effet ARN Violet", "Ondes violettes en cascade pour les réussites ARN.", 1200, "#B05CFF");
            Fx("fx-crispr", "Effet CRISPR Rouge", "Scan rouge : chaque édition genomebrille.", 2000, "#FF3B4E");
            Fx("fx-quantique", "Effet Quantique", "Particules quantiques autour des succès majeurs.", 3500, "#7CFFB2");
            Fx("fx-holo", "Effet Holographique", "Projection holographique arc-en-ciel pour les paliers d'élite.", 5000, "#FF7AE0");

            // ---- Apparences des bases ----
            St("st-classique", "Classique", "Le style signature HELIX.", 0);
            St("st-holo", "Holographique", "Bases en gras holographique.", 1500);
            St("st-neon", "Néon", "Contours lumineux, texte vif.", 2500);
            St("st-cristal", "Cristal", " Bases fines et élancées, style gemme.", 4000);
            St("st-futur", "Futuriste", "Design avant-gardiste pour génomes du futur.", 6000);
        }

        private void Fx(string id, string name, string desc, int price, string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            _items.Add(new CosmeticItem { id = id, displayName = name, description = desc, price = price, isEffect = true, color = c });
        }

        private void St(string id, string name, string desc, int price)
        {
            _items.Add(new CosmeticItem { id = id, displayName = name, description = desc, price = price, isEffect = false, color = Color.white });
        }

        public CosmeticItem Find(string id)
        {
            for (int i = 0; i < _items.Count; i++)
                if (_items[i].id == id) return _items[i];
            return null;
        }

        public List<CosmeticItem> OfKind(bool effect)
        {
            var list = new List<CosmeticItem>();
            foreach (var it in _items)
                if (it.isEffect == effect) list.Add(it);
            return list;
        }

        // ---------------------------------------------------------------
        // Possession / équipement
        // ---------------------------------------------------------------

        private List<string> OwnedList(CosmeticItem it)
            => it.isEffect ? _progress.Data.ownedEffectIds : _progress.Data.ownedStyleIds;

        private string EquippedId(CosmeticItem it)
            => it.isEffect ? _progress.Data.equippedEffectId : _progress.Data.equippedStyleId;

        public bool IsOwned(CosmeticItem it)
            => it != null && (it.IsFree || OwnedList(it).Contains(it.id));

        public bool IsEquipped(CosmeticItem it)
            => it != null && EquippedId(it) == it.id;

        public bool Buy(CosmeticItem it)
        {
            if (it == null || IsOwned(it)) return it != null && IsOwned(it);
            if (!_progress.TrySpendResearchPoints(it.price)) return false;
            OwnedList(it).Add(it.id);
            Changed?.Invoke();
            _progress.Save.Save();
            return true;
        }

        public bool Equip(CosmeticItem it)
        {
            if (it == null || !IsOwned(it)) return false;
            if (it.isEffect) _progress.Data.equippedEffectId = it.id;
            else
            {
                _progress.Data.equippedStyleId = it.id;
                ApplyStyleFont();
            }
            Changed?.Invoke();
            _progress.Save.Save();
            return true;
        }

        /// <summary>Id de l'effet actuellement équipé (string.Empty = aucun).</summary>
        public string ActiveEffectId => _progress.Data.equippedEffectId;

        /// <summary>Couleur de l'effet équipé (blanc si aucun).</summary>
        public Color ActiveEffectColor
        {
            get
            {
                var it = Find(_progress.Data.equippedEffectId);
                return it != null ? it.color : Color.white;
            }
        }

        /// <summary>FontStyle de l'apparence équipée, appliqué aux bases.</summary>
        private void ApplyStyleFont()
        {
            switch (_progress.Data.equippedStyleId)
            {
                case "st-holo": LabelFontStyle = FontStyle.Bold; break;
                case "st-neon": LabelFontStyle = FontStyle.Bold; break;
                case "st-cristal": LabelFontStyle = FontStyle.Italic; break;
                case "st-futur": LabelFontStyle = FontStyle.Bold | FontStyle.Italic; break;
                default: LabelFontStyle = FontStyle.Normal; break;
            }
        }

        // ---------------------------------------------------------------
        // Debug
        // ---------------------------------------------------------------

        public void DebugUnlockAll()
        {
            foreach (var it in _items)
            {
                var owned = OwnedList(it);
                if (!owned.Contains(it.id)) owned.Add(it.id);
            }
            Changed?.Invoke();
            _progress.Save.Save();
        }

        public void DebugReset()
        {
            _progress.Data.ownedEffectIds.Clear();
            _progress.Data.equippedEffectId = string.Empty;
            _progress.Data.ownedStyleIds.Clear();
            _progress.Data.equippedStyleId = DefaultStyleId;
            ApplyStyleFont();
            Changed?.Invoke();
            _progress.Save.Save();
        }
    }
}
