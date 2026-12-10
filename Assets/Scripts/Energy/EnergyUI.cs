using System;
using BioDoku.UI;
using BioDoku.View;
using UnityEngine;
using UnityEngine.UI;

namespace BioDoku.Energy
{
    /// <summary>
    /// Affiche l'Energie Scientifique (3 coeurs) : "coeur coeur coeur  2/3".
    /// Attach(parent, mgr) cree la ligne ; se rafraichit via mgr.Changed.
    /// Sert pour le menu (MenuManager) et l'ecran de jeu (GameManager).
    /// </summary>
    public sealed class EnergyUI : MonoBehaviour
    {
        private EnergyManager _mgr;
        private Text[] _hearts;
        private Text _countText;

        private static readonly Color OnC = new Color(0.95f, 0.45f, 0.55f);
        private static readonly Color OffC = new Color(0.35f, 0.38f, 0.45f, 0.8f);

        /// <summary>Cree et attache l'indicateur en haut a gauche du parent.</summary>
        public static EnergyUI Attach(RectTransform parent, EnergyManager mgr)
        {
            if (parent == null || mgr == null) return null;
            var go = new GameObject("EnergyUI", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(18f, -14f);
            rt.sizeDelta = new Vector2(160f, 34f);

            var ui = go.AddComponent<EnergyUI>();
            ui.Build(mgr);
            return ui;
        }

        private void Build(EnergyManager mgr)
        {
            _mgr = mgr;
            _hearts = new Text[EnergyManager.MaxEnergy];
            var hlg = gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 2f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            for (int i = 0; i < _hearts.Length; i++)
            {
                _hearts[i] = UiFactory.CreateText(gameObject.GetComponent<RectTransform>(), $"Heart{i}",
                    "♥", 24, TextAnchor.MiddleCenter, OnC);
                var le = _hearts[i].gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 26f;
                le.preferredHeight = 30f;
            }

            _countText = UiFactory.CreateText(gameObject.GetComponent<RectTransform>(), "Count",
                string.Empty, 20, TextAnchor.MiddleLeft, new Color(0.9f, 0.9f, 0.95f));
            var cle = _countText.gameObject.AddComponent<LayoutElement>();
            cle.preferredWidth = 60f;
            cle.preferredHeight = 30f;
            _countText.horizontalOverflow = HorizontalWrapMode.Overflow;

            Refresh();
            mgr.Changed += Refresh;
        }

        private void OnDestroy() { if (_mgr != null) _mgr.Changed -= Refresh; }

        private void Refresh()
        {
            if (_mgr == null) return;
            int cur = _mgr.Current;
            for (int i = 0; i < _hearts.Length; i++)
                if (_hearts[i] != null) _hearts[i].color = i < cur ? OnC : OffC;
            if (_countText != null) _countText.text = $"{cur}/{_mgr.Max}";
        }
    }
}
