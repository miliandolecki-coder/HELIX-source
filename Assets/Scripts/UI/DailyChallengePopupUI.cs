using System.Collections;
using BioDoku.Audio;
using BioDoku.Progression;
using BioDoku.View;
using UnityEngine;
using UnityEngine.UI;

namespace BioDoku.UI
{
    /// <summary>
    /// Popup de reussite du defi quotidien : "Defi Quotidien Termine +100 RP"
    /// avec bouton [RECLAMER]. Une seule reclamation par jour (logique dans
    /// DailyChallengeManager). Gere par PopupManager.
    /// </summary>
    public sealed class DailyChallengePopupUI : MonoBehaviour
    {
        private GameObject _panel;
        private RectTransform _root;
        private Text _titleText;
        private Text _descText;
        private Text _rewardText;
        private Button _claimButton;
        private Text _claimLabel;
        private DailyChallengeManager _manager;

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

        /// <summary>Affiche la popup de reussite, puis onClosed apres reclamation.</summary>
        public void Show(DailyChallengeManager manager, System.Action onClosed = null)
        {
            if (manager == null || !manager.HasPendingClaim) { onClosed?.Invoke(); return; }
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
            while (_panel.activeSelf && _claimButton != null && _claimButton.interactable)
                yield return null;
            yield return new WaitForSecondsRealtime(1.4f);
            _panel.SetActive(false);
            onClosed?.Invoke();
        }

        private void Populate()
        {
            _titleText.text = "DÉFI QUOTIDIEN TERMINÉ";
            _titleText.color = Theme.gold;
            _descText.text = _manager.Description;
            _rewardText.text = $"+{_manager.RewardRp} RP";
            _claimLabel.text = "RÉCLAMER";
            _claimButton.interactable = true;
        }

        private void OnClaimClicked()
        {
            if (_manager == null) return;
            int rp = _manager.Claim();
            if (rp <= 0) return;

            AudioManager.Instance?.Play(SfxId.RewardSmall);
            _claimLabel.text = "RÉCUPÉRÉ ✓";
            _claimButton.interactable = false;
            _rewardText.text = $"+{rp} RP gagnés !";
            StartCoroutine(UIAnim.PunchScale(_rewardText.rectTransform));
        }

        private UITheme Theme => UITheme.Instance;

        private GameObject BuildPanel(RectTransform root)
        {
            var go = new GameObject("DailyChallengePopup", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(root, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var theme = UITheme.Instance;

            // Voile modal.
            var dim = UiFactory.CreateImage(rt, "Dim", new Color(0f, 0.01f, 0.03f, 0.68f));
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = Vector2.zero;
            dim.rectTransform.offsetMax = Vector2.zero;
            dim.raycastTarget = true;

            // Panneau centre : ~44 % x ~34 % de l'ecran.
            var panel = UiFactory.CreateRect("Panel", rt);
            panel.anchorMin = new Vector2(0.28f, 0.33f);
            panel.anchorMax = new Vector2(0.72f, 0.67f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var image = panel.gameObject.AddComponent<Image>();
            image.sprite = UiFactory.GetRoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = theme != null
                ? new Color(theme.panelBackground.r, theme.panelBackground.g,
                    theme.panelBackground.b, 0.97f)
                : new Color(0.04f, 0.08f, 0.16f, 0.97f);

            _titleText = UiFactory.CreateText(panel, "Title", "DÉFI QUOTIDIEN TERMINÉ", 30,
                TextAnchor.MiddleCenter, theme != null ? theme.gold : Color.yellow, title: true);
            PlaceTop(_titleText.rectTransform, 30f, 48f);

            _descText = UiFactory.CreateText(panel, "Desc", string.Empty, 20,
                TextAnchor.MiddleCenter, theme != null ? theme.textSecondary : Color.gray);
            PlaceTop(_descText.rectTransform, 84f, 30f);

            _rewardText = UiFactory.CreateText(panel, "Reward", string.Empty, 44,
                TextAnchor.MiddleCenter, theme != null ? theme.accent : Color.white, title: true);
            PlaceTop(_rewardText.rectTransform, 130f, 60f);

            _claimButton = UiFactory.CreateButton(panel, "ClaimButton", "RÉCLAMER", OnClaimClicked,
                new Vector2(0f, 64f), 26, UITheme.ButtonRole.Primary);
            var brt = _claimButton.transform as RectTransform;
            brt.anchorMin = new Vector2(0.25f, 0f);
            brt.anchorMax = new Vector2(0.75f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, 26f);
            brt.sizeDelta = new Vector2(0f, 64f);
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
