using System.Collections;
using BioDoku.Audio;
using BioDoku.Progression;
using BioDoku.View;
using UnityEngine;
using UnityEngine.UI;

namespace BioDoku.UI
{
    /// <summary>
    /// Popup de mission hebdomadaire terminee : titre, recompense, [RECLAMER].
    /// Gere par PopupManager. La logique de claim est dans WeeklyMissionManager.
    /// </summary>
    public sealed class WeeklyMissionPopupUI : MonoBehaviour
    {
        private GameObject _panel;
        private RectTransform _root;
        private Text _titleText;
        private Text _missionText;
        private Text _rewardText;
        private Button _claimButton;
        private Text _claimLabel;
        private WeeklyMissionManager _manager;
        private int _index = -1;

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

        /// <summary>Affiche la popup pour la mission index, puis onClosed.</summary>
        public void Show(WeeklyMissionManager manager, int index, System.Action onClosed = null)
        {
            if (manager == null || index < 0 || index >= manager.Missions.Count ||
                !manager.HasPendingClaim(index))
            {
                onClosed?.Invoke();
                return;
            }
            _manager = manager;
            _index = index;
            Populate();
            _panel.SetActive(true);
            var rt = (RectTransform)_panel.transform;
            rt.localScale = Vector3.one * 0.92f;
            StartCoroutine(UIAnim.PunchScale(rt));
            StartCoroutine(VisibleRoutine(onClosed));
        }

        private IEnumerator VisibleRoutine(System.Action onClosed)
        {
            while (_panel.activeSelf && _claimButton != null && _claimButton.interactable)
                yield return null;
            yield return new WaitForSecondsRealtime(1.4f);
            _panel.SetActive(false);
            onClosed?.Invoke();
        }

        private void Populate()
        {
            var m = _manager.Mission(_index);
            _titleText.text = "MISSION TERMINÉE";
            _titleText.color = Theme.gold;
            _missionText.text = m.title;
            _rewardText.text = m.reward.Label;
            _claimLabel.text = "RÉCLAMER";
            _claimButton.interactable = true;
        }

        private void OnClaimClicked()
        {
            if (_manager == null) return;
            if (!_manager.Claim(_index)) return;

            AudioManager.Instance?.Play(SfxId.RewardSmall);
            _claimLabel.text = "RÉCUPÉRÉ ✓";
            _claimButton.interactable = false;
            _rewardText.text = "Récompense obtenue !";
            StartCoroutine(UIAnim.PunchScale(_rewardText.rectTransform));
        }

        private UITheme Theme => UITheme.Instance;

        private GameObject BuildPanel(RectTransform root)
        {
            var go = new GameObject("WeeklyMissionPopup", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(root, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var theme = UITheme.Instance;

            var dim = UiFactory.CreateImage(rt, "Dim", new Color(0f, 0.01f, 0.03f, 0.68f));
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = Vector2.zero;
            dim.rectTransform.offsetMax = Vector2.zero;
            dim.raycastTarget = true;

            var panel = UiFactory.CreateRect("Panel", rt);
            panel.anchorMin = new Vector2(0.30f, 0.36f);
            panel.anchorMax = new Vector2(0.70f, 0.64f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var image = panel.gameObject.AddComponent<Image>();
            image.sprite = UiFactory.GetRoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = theme != null
                ? new Color(theme.panelBackground.r, theme.panelBackground.g,
                    theme.panelBackground.b, 0.97f)
                : new Color(0.04f, 0.08f, 0.16f, 0.97f);

            _titleText = UiFactory.CreateText(panel, "Title", "MISSION TERMINÉE", 28,
                TextAnchor.MiddleCenter, theme != null ? theme.gold : Color.yellow, title: true);
            PlaceTop(_titleText.rectTransform, 26f, 44f);

            _missionText = UiFactory.CreateText(panel, "Mission", string.Empty, 20,
                TextAnchor.MiddleCenter, theme != null ? theme.textPrimary : Color.white);
            PlaceTop(_missionText.rectTransform, 76f, 30f);

            _rewardText = UiFactory.CreateText(panel, "Reward", string.Empty, 40,
                TextAnchor.MiddleCenter, theme != null ? theme.accent : Color.white, title: true);
            PlaceTop(_rewardText.rectTransform, 118f, 56f);

            _claimButton = UiFactory.CreateButton(panel, "ClaimButton", "RÉCLAMER", OnClaimClicked,
                new Vector2(0f, 62f), 25, UITheme.ButtonRole.Primary);
            var brt = _claimButton.transform as RectTransform;
            brt.anchorMin = new Vector2(0.25f, 0f);
            brt.anchorMax = new Vector2(0.75f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, 24f);
            brt.sizeDelta = new Vector2(0f, 62f);
            _claimLabel = _claimButton.GetComponentInChildren<Text>();

            return go;
        }

        private static void PlaceTop(RectTransform rt, float top, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -top);
            rt.sizeDelta = new Vector2(-32f, height);
        }
    }
}
