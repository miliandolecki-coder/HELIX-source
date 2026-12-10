using System.Collections;
using BioDoku.Progression;
using BioDoku.View;
using UnityEngine;
using UnityEngine.UI;

namespace BioDoku.UI
{
    /// <summary>
    /// Popup de notification de succes : "Succes debloque — nom — description".
    /// Une seule popup a la fois : le PopupManager gere la file d'attente
    /// et appelle Closed() via onClosed quand l'affichage se termine.
    /// </summary>
    public sealed class AchievementPopupUI : MonoBehaviour
    {
        private const float DisplaySeconds = 3.2f;

        private GameObject _panel;
        private Text _nameText;
        private Text _descText;
        private RectTransform _root;

        public void Initialize(RectTransform root)
        {
            _root = root;
            _panel = BuildPanel(root);
            _panel.SetActive(false);
        }

        /// <summary>Reconstruit le panneau avec les couleurs du theme courant (boutique).</summary>
        public void RefreshTheme()
        {
            if (_panel != null) Destroy(_panel);
            _panel = BuildPanel(_root);
            _panel.SetActive(false);
        }

        /// <summary>
        /// Affiche un succes pendant DisplaySeconds puis cache le panneau
        /// et notifie via onClosed (le PopupManager enchaine la suite).
        /// </summary>
        public void Show(AchievementDefinition def, System.Action onClosed = null)
        {
            if (def == null) { onClosed?.Invoke(); return; }
            StartCoroutine(ShowRoutine(def, onClosed));
        }

        private IEnumerator ShowRoutine(AchievementDefinition def, System.Action onClosed)
        {
            _nameText.text = $"{def.icon}  {def.displayName}";
            _descText.text = def.description;
            _panel.SetActive(true);
            var panelRT = (RectTransform)_panel.transform;
            panelRT.localScale = Vector3.one * 0.9f;
            StartCoroutine(UIAnim.PunchScale(panelRT));
            CelebrationFX.AchievementBurst(transform.parent as RectTransform,
                ((RectTransform)transform).anchoredPosition);

            yield return new WaitForSecondsRealtime(DisplaySeconds);
            _panel.SetActive(false);
            onClosed?.Invoke();
        }

        private GameObject BuildPanel(RectTransform root)
        {
            var go = new GameObject("AchievementPopup", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(root, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -24f);
            rt.sizeDelta = new Vector2(520f, 104f);

            var theme = UITheme.Instance;
            var image = go.AddComponent<Image>();
            image.sprite = UiFactory.GetRoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = theme != null ? theme.panelBackground : new Color(0.05f, 0.1f, 0.2f, 0.95f);

            var title = UiFactory.CreateText(rt, "Title", "SUCCÈS DÉBLOQUÉ", 15,
                TextAnchor.MiddleCenter, theme != null ? theme.gold : new Color(1f, 0.85f, 0.4f));
            var titleRT = title.rectTransform;
            titleRT.anchorMin = new Vector2(0f, 0.64f);
            titleRT.anchorMax = new Vector2(1f, 1f);
            titleRT.offsetMin = Vector2.zero;
            titleRT.offsetMax = Vector2.zero;

            _nameText = UiFactory.CreateText(rt, "Name", string.Empty, 24,
                TextAnchor.MiddleCenter, theme != null ? theme.textPrimary : Color.white);
            var nameRT = _nameText.rectTransform;
            nameRT.anchorMin = new Vector2(0f, 0.32f);
            nameRT.anchorMax = new Vector2(1f, 0.68f);
            nameRT.offsetMin = Vector2.zero;
            nameRT.offsetMax = Vector2.zero;

            _descText = UiFactory.CreateText(rt, "Desc", string.Empty, 17,
                TextAnchor.MiddleCenter, theme != null ? theme.textSecondary : new Color(0.8f, 0.85f, 0.95f));
            var descRT = _descText.rectTransform;
            descRT.anchorMin = new Vector2(0f, 0f);
            descRT.anchorMax = new Vector2(1f, 0.36f);
            descRT.offsetMin = new Vector2(20f, 4f);
            descRT.offsetMax = new Vector2(-20f, 0f);

            return go;
        }
    }
}
