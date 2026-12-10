using System;
using BioDoku.UI;
using BioDoku.View;
using UnityEngine;
using UnityEngine.UI;

namespace BioDoku.Energy
{
    /// <summary>
    /// Popup "Laboratoire de Recherche" : s'ouvre quand l'energie est epuisee.
    /// Propose : aller au Codex (quiz = energie), +1 energie (100 RP),
    /// recharge complete (250 RP), fermeture. Gere par PopupManager.
    /// </summary>
    public sealed class EnergyPopupUI : MonoBehaviour
    {
        private RectTransform _root;
        private GameObject _panel;
        private EnergyManager _mgr;
        private Action _onClosed;
        private Action _onCodex;
        private Text _statusText;
        private Text _buyOneLabel;
        private Text _buyRefillLabel;
        private Button _buyOneButton;
        private Button _buyRefillButton;
        private Button _codexButton;

        private static readonly Color PanelC = new Color(0.06f, 0.10f, 0.14f);
        private static readonly Color GoldC = new Color(0.95f, 0.78f, 0.30f);
        private static readonly Color TxtP = new Color(0.93f, 0.95f, 0.98f);
        private static readonly Color Txt2 = new Color(0.62f, 0.68f, 0.76f);
        private static readonly Color GoodC = new Color(0.35f, 0.85f, 0.55f);

        public void Initialize(RectTransform root)
        {
            _root = root;
            _panel = BuildPanel(root);
            _panel.SetActive(false);
        }

        /// <summary>Ouvre le laboratoire. onCodex = callback menu (ouvre le Codex).</summary>
        public void Show(EnergyManager mgr, Action onCodex, Action onClosed = null)
        {
            _mgr = mgr;
            _onCodex = onCodex;
            _onClosed = onClosed;
            Refresh();
            _panel.SetActive(true);
        }

        private void Refresh()
        {
            if (_mgr == null) return;
            int cur = _mgr.Current;
            int nextMin = (int)(_mgr.SecondsToNext / 60.0);
            _statusText.text = cur <= 0
                ? $"Énergie épuisée — 0/{_mgr.Max}\n" +
                  $"Prochaine énergie dans ~{Mathf.Max(1, nextMin)} min.\n" +
                  $"Réussissez un quiz à {EnergyManager.QuizMinPercent} %+ pour en gagner une (max {_mgr.QuizRemainingToday} aujourd'hui)."
                : $"Énergie : {cur}/{_mgr.Max} — prochaine dans ~{Mathf.Max(1, nextMin)} min";
            _statusText.color = cur <= 0 ? new Color(0.95f, 0.45f, 0.55f) : TxtP;

            bool canBuyOne = cur < _mgr.Max;
            bool canRefill = cur < _mgr.Max;
            _buyOneButton.interactable = canBuyOne;
            _buyRefillButton.interactable = canRefill;
            _buyOneLabel.text = $"+1 ÉNERGIE — 100 RP";
            _buyRefillLabel.text = $"RECHARGE COMPLÈTE — 250 RP";
        }

        private void OnCodexClicked()
        {
            Close();
            _onCodex?.Invoke();
        }

        private void OnBuyOne()
        {
            if (_mgr != null && _mgr.BuyOne()) Refresh();
        }

        private void OnBuyRefill()
        {
            if (_mgr != null && _mgr.BuyRefill()) Refresh();
        }

        private void Close()
        {
            _panel.SetActive(false);
            _onClosed?.Invoke();
        }

        private GameObject BuildPanel(RectTransform root)
        {
            var go = new GameObject("EnergyPopup", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(root, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var dim = UiFactory.CreateImage(rt, "Dim", new Color(0f, 0.01f, 0.03f, 0.72f));
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = Vector2.zero;
            dim.rectTransform.offsetMax = Vector2.zero;
            dim.raycastTarget = true;

            var panel = UiFactory.CreateRect("Panel", rt);
            panel.anchorMin = new Vector2(0.28f, 0.28f);
            panel.anchorMax = new Vector2(0.72f, 0.72f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var image = panel.gameObject.AddComponent<Image>();
            image.sprite = UiFactory.GetRoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = new Color(PanelC.r, PanelC.g, PanelC.b, 0.97f);

            var vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.padding = new RectOffset(36, 36, 24, 24);

            var title = UiFactory.CreateText(panel, "Title", "LABORATOIRE DE RECHERCHE", 24,
                TextAnchor.MiddleCenter, GoldC, title: true);
            LE(title.gameObject, h: 36f);

            _statusText = UiFactory.CreateText(panel, "Status", string.Empty, 19,
                TextAnchor.UpperCenter, TxtP);
            _statusText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _statusText.verticalOverflow = VerticalWrapMode.Overflow;
            LE(_statusText.gameObject, h: 120f);

            var hint = UiFactory.CreateText(panel, "Hint",
                "Les quiz du Codex (score ≥ 80 %) restaurent de l'énergie.",
                16, TextAnchor.MiddleCenter, Txt2);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            LE(hint.gameObject, h: 44f);

            _codexButton = UiFactory.CreateButton(panel, "CodexButton",
                "OUVRIR LE CODEX — faire un quiz", OnCodexClicked,
                new Vector2(0f, 58f), 20, UI.UITheme.ButtonRole.Primary);
            LE(_codexButton.gameObject, h: 58f);

            _buyOneButton = UiFactory.CreateButton(panel, "BuyOne",
                "+1 ÉNERGIE — 100 RP", OnBuyOne,
                new Vector2(0f, 52f), 18, UI.UITheme.ButtonRole.Secondary);
            LE(_buyOneButton.gameObject, h: 52f);
            _buyOneLabel = _buyOneButton.GetComponentInChildren<Text>();

            _buyRefillButton = UiFactory.CreateButton(panel, "BuyRefill",
                "RECHARGE COMPLÈTE — 250 RP", OnBuyRefill,
                new Vector2(0f, 52f), 18, UI.UITheme.ButtonRole.Secondary);
            LE(_buyRefillButton.gameObject, h: 52f);
            _buyRefillLabel = _buyRefillButton.GetComponentInChildren<Text>();

            var close = UiFactory.CreateButton(panel, "CloseButton", "FERMER",
                Close, new Vector2(0f, 48f), 18, UI.UITheme.ButtonRole.Secondary);
            LE(close.gameObject, h: 48f);

            return go;
        }

        private static LayoutElement LE(GameObject go, float h)
        {
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = h;
            return le;
        }
    }
}
