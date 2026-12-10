using System.Collections;
using BioDoku.Audio;
using BioDoku.Progression;
using BioDoku.Shop;
using BioDoku.View;
using UnityEngine;
using UnityEngine.UI;

namespace BioDoku.UI
{
    /// <summary>
    /// Popup de recompense quotidienne : les 7 jours de la serie, la recompense
    /// du jour, le total gagne, et le bouton [RECLAMER]. Gere par PopupManager
    /// (whoosh d'ouverture/fermeture automatique).
    /// Panneau proportionnel (~64 % x 54 % de l'ecran) + voile modal assombri.
    /// </summary>
    public sealed class DailyRewardPopupUI : MonoBehaviour
    {
        private sealed class DayCell
        {
            public Image bg;
            public Text stateText;
            public Text dayText;
            public Text rewardText;
        }

        private GameObject _panel;
        private RectTransform _root;
        private Text _titleText;
        private Text _streakText;
        private Text _infoText;
        private Text _rewardPreviewText;
        private Text _bonusText;
        private Button _claimButton;
        private Text _claimLabel;
        private readonly DayCell[] _cells = new DayCell[7];
        private DailyRewardManager _manager;

        public void Initialize(RectTransform root)
        {
            _root = root;
            _panel = BuildPanel(root);
            _panel.SetActive(false);
        }

        /// <summary>Reconstruit le panneau avec les couleurs du theme courant.</summary>
        public void RefreshTheme()
        {
            if (_panel != null) Destroy(_panel);
            _panel = BuildPanel(_root);
            _panel.SetActive(false);
        }

        /// <summary>Affiche la popup avec les donnees du manager, puis onClosed.</summary>
        public void Show(DailyRewardManager manager, System.Action onClosed = null)
        {
            if (manager == null) { onClosed?.Invoke(); return; }
            _manager = manager;
            Populate();
            _panel.SetActive(true);
            var rt = (RectTransform)_panel.transform;
            rt.localScale = Vector3.one * 0.92f;
            StartCoroutine(UIAnim.PunchScale(rt));
            StartCoroutine(VisibleRoutine(onClosed));
        }

        private IEnumerator VisibleRoutine(System.Action onClosed)
        {
            // Attend le clic [RECLAMER] (le bouton devient non-interactif apres).
            while (_panel.activeSelf && _claimButton != null && _claimButton.interactable)
                yield return null;
            yield return new WaitForSecondsRealtime(1.5f);
            _panel.SetActive(false);
            onClosed?.Invoke();
        }

        private void Populate()
        {
            var d = _manager;
            int current = d.CurrentDay;
            int claimedCount = current - 1; // jours deja obtenus dans le cycle
            bool day7 = current == DailyRewardManager.Rewards.Length;

            _titleText.text = day7 ? "BONUS DE SÉRIE !" : "RÉCOMPENSE QUOTIDIENNE";
            _titleText.color = day7 ? Theme.gold : Theme.primary;
            _streakText.text = $"Série actuelle : {Mathf.Max(1, d.Streak)} jour{(d.Streak > 1 ? "s" : string.Empty)}";
            _infoText.text = $"Récompenses récupérées : {d.StatsDailyClaims}    •    Total gagné : {d.TotalDailyRp} RP";
            _rewardPreviewText.text = $"Récompense du Jour {current} :  +{d.PendingReward} RP";
            _rewardPreviewText.color = Theme.accent;
            _bonusText.gameObject.SetActive(day7);
            _bonusText.text = "+500 RP — bonus de série !";

            for (int i = 0; i < _cells.Length; i++)
            {
                var c = _cells[i];
                bool claimed = i < claimedCount;
                bool today = i == current - 1;
                c.dayText.text = $"JOUR {i + 1}";
                c.rewardText.text = $"+{DailyRewardManager.Rewards[i]} RP";

                if (claimed)
                {
                    c.stateText.text = "RÉCUPÉRÉ";
                    c.stateText.color = Theme.accent;
                    c.dayText.color = Theme.accent;
                    c.rewardText.color = Theme.textPrimary;
                    c.bg.color = Tint(Theme.accent, 0.20f);
                }
                else if (today)
                {
                    c.stateText.text = "AUJOURD'HUI";
                    c.stateText.color = Theme.gold;
                    c.dayText.color = Theme.primary;
                    c.rewardText.color = Theme.textPrimary;
                    c.bg.color = Tint(Theme.primary, 0.32f);
                }
                else
                {
                    c.stateText.text = "VERROUILLÉ";
                    c.stateText.color = Theme.textSecondary;
                    c.dayText.color = Theme.textSecondary;
                    c.rewardText.color = Theme.textSecondary;
                    c.bg.color = Tint(Theme.textSecondary, 0.10f);
                }
            }

            _claimLabel.text = $"RÉCLAMER  +{d.PendingReward} RP";
            _claimButton.interactable = true;
        }

        private void OnClaimClicked()
        {
            if (_manager == null) return;
            int rp = _manager.Claim();
            if (rp <= 0) return;

            bool day7 = _manager.ClaimedDay7;
            AudioManager.Instance?.Play(day7 ? SfxId.Achievement : SfxId.RewardSmall);
            _claimLabel.text = "RÉCUPÉRÉ ✓";
            _claimButton.interactable = false;
            _rewardPreviewText.text = $"+{rp} RP gagnés !";
            _rewardPreviewText.color = day7 ? Theme.gold : Theme.accent;
            _bonusText.gameObject.SetActive(day7);
            StartCoroutine(UIAnim.PunchScale(_rewardPreviewText.rectTransform));
        }

        private UITheme Theme => UITheme.Instance;

        private static Color Tint(Color c, float a) => new Color(c.r, c.g, c.b, a);

        // ---------------------------------------------------------------
        // Construction : panneau proportionnel + voile modal
        // ---------------------------------------------------------------

        private GameObject BuildPanel(RectTransform root)
        {
            var go = new GameObject("DailyRewardPopup", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(root, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var theme = UITheme.Instance;

            // Voile modal : assombrit tout le contenu derriere la popup.
            var dim = UiFactory.CreateImage(rt, "Dim", new Color(0f, 0.01f, 0.03f, 0.68f));
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = Vector2.zero;
            dim.rectTransform.offsetMax = Vector2.zero;
            dim.raycastTarget = true;

            // Panneau : ~64 % de la largeur, ~54 % de la hauteur de l'ecran.
            var panel = UiFactory.CreateRect("Panel", rt);
            panel.anchorMin = new Vector2(0.18f, 0.23f);
            panel.anchorMax = new Vector2(0.82f, 0.77f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var image = panel.gameObject.AddComponent<Image>();
            image.sprite = UiFactory.GetRoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = theme != null
                ? new Color(theme.panelBackground.r, theme.panelBackground.g,
                    theme.panelBackground.b, 0.97f)
                : new Color(0.04f, 0.08f, 0.16f, 0.97f);

            BuildContent(panel, theme);
            return go;
        }

        private void BuildContent(RectTransform panel, UITheme theme)
        {
            _titleText = UiFactory.CreateText(panel, "Title", "RÉCOMPENSE QUOTIDIENNE", 36,
                TextAnchor.MiddleCenter, theme != null ? theme.primary : Color.white, title: true);
            PlaceTop(_titleText.rectTransform, 26f, 56f);

            _streakText = UiFactory.CreateText(panel, "Streak", string.Empty, 21,
                TextAnchor.MiddleCenter, theme != null ? theme.gold : Color.white);
            PlaceTop(_streakText.rectTransform, 88f, 32f);

            BuildDayGrid(panel);

            _infoText = UiFactory.CreateText(panel, "Info", string.Empty, 18,
                TextAnchor.MiddleCenter, theme != null ? theme.textSecondary : Color.gray);
            PlaceBand(_infoText.rectTransform, 0.32f, 0.39f);

            _rewardPreviewText = UiFactory.CreateText(panel, "RewardPreview", string.Empty, 24,
                TextAnchor.MiddleCenter, theme != null ? theme.accent : Color.white);
            PlaceBand(_rewardPreviewText.rectTransform, 0.24f, 0.31f);

            _bonusText = UiFactory.CreateText(panel, "Bonus", string.Empty, 21,
                TextAnchor.MiddleCenter, theme != null ? theme.gold : Color.yellow);
            PlaceBand(_bonusText.rectTransform, 0.17f, 0.235f);

            _claimButton = UiFactory.CreateButton(panel, "ClaimButton", "RÉCLAMER", OnClaimClicked,
                new Vector2(0f, 68f), 26, UITheme.ButtonRole.Primary);
            var brt = _claimButton.transform as RectTransform;
            // Bouton large : 44 % de la largeur du panneau, colle en bas.
            brt.anchorMin = new Vector2(0.28f, 0f);
            brt.anchorMax = new Vector2(0.72f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, 24f);
            brt.sizeDelta = new Vector2(0f, 68f);
            _claimLabel = _claimButton.GetComponentInChildren<Text>();
        }

        /// <summary>Grille horizontale des 7 jours : HorizontalLayoutGroup + cartes flexibles.</summary>
        private void BuildDayGrid(RectTransform panel)
        {
            var grid = UiFactory.CreateRect("DayGrid", panel);
            grid.anchorMin = new Vector2(0.05f, 0.42f);
            grid.anchorMax = new Vector2(0.95f, 0.76f);
            grid.offsetMin = Vector2.zero;
            grid.offsetMax = Vector2.zero;

            var layout = grid.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            for (int i = 0; i < _cells.Length; i++)
            {
                var card = UiFactory.CreateRect($"Day{i + 1}", grid);
                var cimg = card.gameObject.AddComponent<Image>();
                cimg.sprite = UiFactory.GetRoundedSprite();
                cimg.type = Image.Type.Sliced;

                var cell = new DayCell { bg = cimg };

                cell.stateText = UiFactory.CreateText(card, "State", string.Empty, 15,
                    TextAnchor.MiddleCenter, Color.white);
                PlaceCardText(cell.stateText.rectTransform, 0.80f, 0.97f);

                cell.dayText = UiFactory.CreateText(card, "Day", string.Empty, 24,
                    TextAnchor.MiddleCenter, Color.white);
                PlaceCardText(cell.dayText.rectTransform, 0.44f, 0.76f);

                cell.rewardText = UiFactory.CreateText(card, "Reward", string.Empty, 26,
                    TextAnchor.MiddleCenter, Color.white, title: true);
                PlaceCardText(cell.rewardText.rectTransform, 0.10f, 0.42f);

                _cells[i] = cell;
            }
        }

        /// <summary>Bande verticale dans une carte (yMin/yMax en fraction, depuis le bas).</summary>
        private static void PlaceCardText(RectTransform rt, float yMin, float yMax)
        {
            rt.anchorMin = new Vector2(0f, yMin);
            rt.anchorMax = new Vector2(1f, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        /// <summary>Bande horizontale pleine largeur dans le panneau (yMin/yMax en fraction).</summary>
        private static void PlaceBand(RectTransform rt, float yMin, float yMax)
        {
            rt.anchorMin = new Vector2(0f, yMin);
            rt.anchorMax = new Vector2(1f, yMax);
            rt.offsetMin = new Vector2(24f, 0f);
            rt.offsetMax = new Vector2(-24f, 0f);
        }

        /// <summary>Texte pleine largeur colle en haut du panneau.</summary>
        private static void PlaceTop(RectTransform rt, float top, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -top);
            rt.sizeDelta = new Vector2(-24f, height);
        }
    }
}
