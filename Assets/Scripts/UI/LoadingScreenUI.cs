using System.Collections;
using BioDoku.View;
using UnityEngine;
using UnityEngine.UI;

namespace BioDoku.UI
{
    /// <summary>
    /// Ecran de chargement "laboratoire ADN" : fond sombre, prefab VFX
    /// Sci-Fi (VisualX) en arriere-plan, titre, barre de progression animee.
    /// Duree minimale volontaire (~1,4 s) pour que l'effet soit visible
    /// meme si le chargement est instantane. Fallback UI pur si le prefab
    /// VFX est introuvable.
    /// </summary>
    public sealed class LoadingScreenUI : MonoBehaviour
    {
        private const float MinDuration = 1.4f;
        private const float FadeOutDuration = 0.4f;

        private RectTransform _root;
        private Image _barFill;
        private GameObject _vfxInstance;
        private CanvasGroup _group;

        /// <summary>Construit l'ecran sous le Canvas et le lance.</summary>
        public static LoadingScreenUI Show(RectTransform canvasRoot)
        {
            var go = new GameObject("LoadingScreen", typeof(RectTransform), typeof(LoadingScreenUI));
            var rt = (RectTransform)go.transform;
            rt.SetParent(canvasRoot, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var screen = go.GetComponent<LoadingScreenUI>();
            screen._root = rt;
            screen.Build();
            screen.StartCoroutine(screen.Run());
            return screen;
        }

        /// <summary>Appelle quand le chargement est termine : fade out puis destruction.</summary>
        public void Dismiss()
        {
            StopAllCoroutines();
            StartCoroutine(FadeOutAndDestroy());
        }

        private void Build()
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = true;

            var theme = UITheme.Instance;
            var bg = UiFactory.CreateImage(_root, "Background",
                theme != null ? theme.background : new Color(0.035f, 0.067f, 0.122f));
            Stretch(bg.rectTransform);

            // VFX Sci-Fi en fond (prefab du pack VisualX).
            var prefab = Resources.Load<GameObject>("VFX/Prefab/Loading_free_blue");
            if (prefab != null)
            {
                _vfxInstance = Instantiate(prefab, _root);
                // Le prefab VFX n'est pas forcement un RectTransform : ongere les deux cas.
                var vfxRT = _vfxInstance.transform as RectTransform;
                if (vfxRT != null)
                {
                    vfxRT.anchorMin = Vector2.zero;
                    vfxRT.anchorMax = Vector2.one;
                    vfxRT.offsetMin = Vector2.zero;
                    vfxRT.offsetMax = Vector2.zero;
                }
                else
                {
                    _vfxInstance.transform.localPosition = Vector3.zero;
                }
            }

            // Titre
            var title = UiFactory.CreateText(_root, "Title", "H E L I X", 64,
                TextAnchor.MiddleCenter, theme != null ? theme.primary : new Color(0.2f, 0.84f, 1f), title: true);
            var titleRT = title.rectTransform;
            titleRT.anchorMin = titleRT.anchorMax = titleRT.pivot = new Vector2(0.5f, 0.62f);
            titleRT.sizeDelta = new Vector2(900f, 100f);

            var subtitle = UiFactory.CreateText(_root, "Subtitle", "Initialisation du laboratoire ADN…", 22,
                TextAnchor.MiddleCenter, theme != null ? theme.textSecondary : Color.gray);
            var subRT = subtitle.rectTransform;
            subRT.anchorMin = subRT.anchorMax = subRT.pivot = new Vector2(0.5f, 0.54f);
            subRT.sizeDelta = new Vector2(700f, 40f);

            // Barre de progression
            var barBg = UiFactory.CreateImage(_root, "BarBackground", new Color(1f, 1f, 1f, 0.12f));
            var barBGRt = barBg.rectTransform;
            barBGRt.anchorMin = barBGRt.anchorMax = barBGRt.pivot = new Vector2(0.5f, 0.5f);
            barBGRt.anchoredPosition = new Vector2(0f, -40f);
            barBGRt.sizeDelta = new Vector2(480f, 10f);

            _barFill = UiFactory.CreateImage(barBGRt, "BarFill", theme != null ? theme.accent : Color.green);
            var fillRT = _barFill.rectTransform;
            fillRT.anchorMin = new Vector2(0f, 0f);
            fillRT.anchorMax = new Vector2(0f, 1f);
            fillRT.pivot = new Vector2(0f, 0.5f);
            fillRT.offsetMin = Vector2.zero;
            fillRT.offsetMax = Vector2.zero;
        }

        private IEnumerator Run()
        {
            float t = 0f;
            float fill = 0f;
            while (t < MinDuration)
            {
                t += Time.unscaledDeltaTime;
                // Progression asymptotique : rapide puis lente (rendu "travail réel").
                fill = Mathf.Lerp(fill, Mathf.Clamp01(t / MinDuration), Time.unscaledDeltaTime * 4f);
                _barFill.rectTransform.anchorMax = new Vector2(fill, 1f);
                yield return null;
            }
            _barFill.rectTransform.anchorMax = new Vector2(1f, 1f);
            yield return new WaitForSecondsRealtime(0.15f);
            Dismiss();
        }

        private IEnumerator FadeOutAndDestroy()
        {
            float t = 0f;
            float from = _group.alpha;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / FadeOutDuration;
                _group.alpha = Mathf.Lerp(from, 0f, t);
                yield return null;
            }
            Destroy(gameObject);
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
