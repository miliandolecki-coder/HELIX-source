using System.Collections;
using UnityEngine;

namespace BioDoku.UI
{
    /// <summary>
    /// Animations UI légères (coroutines) : fade + scale.
    /// Volontairement minimaliste pour le mobile : pas de DOTween,
    /// pas d'Animator — deux courbes easing simples suffisent.
    /// </summary>
    public static class UIAnim
    {
        private const float FadeDuration = 0.22f;
        private const float ScaleDuration = 0.28f;

        /// <summary>Apparition douce : alpha 0 -> 1 puis scale 0.92 -> 1.</summary>
        public static IEnumerator FadeIn(RectTransform rt, CanvasGroup group = null)
        {
            if (group == null) group = rt.GetComponent<CanvasGroup>();
            if (group == null) group = rt.gameObject.AddComponent<CanvasGroup>();

            var start = rt.localScale;
            rt.localScale = start * 0.92f;
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / FadeDuration;
                float e = EaseOutCubic(Mathf.Clamp01(t));
                group.alpha = e;
                rt.localScale = start * Mathf.Lerp(0.92f, 1f, e);
                yield return null;
            }
            group.alpha = 1f;
            rt.localScale = start;
            group.interactable = true;
            group.blocksRaycasts = true;
        }

        /// <summary>Disparition rapide : alpha -> 0.</summary>
        public static IEnumerator FadeOut(RectTransform rt, CanvasGroup group = null)
        {
            if (group == null) group = rt.GetComponent<CanvasGroup>();
            if (group == null) group = rt.gameObject.AddComponent<CanvasGroup>();

            float from = group.alpha;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / (FadeDuration * 0.7f);
                group.alpha = Mathf.Lerp(from, 0f, EaseOutCubic(Mathf.Clamp01(t)));
                yield return null;
            }
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        /// <summary>Petit "punch" de scale pour feedback de clic / apparition popup.</summary>
        public static IEnumerator PunchScale(RectTransform rt, float from = 0.85f, float duration = 0.22f)
        {
            var start = rt.localScale;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / duration;
                float e = EaseOutBack(Mathf.Clamp01(t));
                rt.localScale = start * Mathf.Lerp(from, 1f, e);
                yield return null;
            }
            rt.localScale = start;
        }

        private static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }
    }
}
