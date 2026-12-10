using UnityEngine;

namespace BioDoku.UI
{
    /// <summary>
    /// Effets de celebration légers : bursts de particules one-shot
    /// construits a l'execution (ParticleSystem natif, materiau par defaut).
    /// Volontairement sobre : ~40 particules max, duree < 1s, aucun asset requis.
    /// Mobile-safe : pas de blend additif couteux, boucles desactivees.
    /// </summary>
    public static class CelebrationFX
    {
        /// <summary>Explosion de particules a une position ecran (coordonnees Canvas).</summary>
        /// <param name="canvasRoot">Parent RectTransform du Canvas.</param>
        /// <param name="anchoredPos">Position dans l'espace du canvas.</param>
        /// <param name="color">Couleur principale des particules.</param>
        /// <param name="count">Nombre de particules (defaut sobre).</param>
        public static void Burst(RectTransform canvasRoot, Vector2 anchoredPos, Color color, int count = 40)
        {
            if (canvasRoot == null) return;

            var go = new GameObject("CelebrationBurst", typeof(RectTransform), typeof(ParticleSystem));
            var rt = (RectTransform)go.transform;
            rt.SetParent(canvasRoot, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = Vector2.zero;

            var ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.8f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(120f, 320f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 64;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 8f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = gradient;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 50;

            ps.Play();
        }

        /// <summary>Burst multicolore palette ADN (victoire).</summary>
        public static void VictoryBurst(RectTransform canvasRoot)
        {
            var theme = UITheme.Instance;
            Burst(canvasRoot, Vector2.zero, theme != null ? theme.accent : new Color(0f, 1f, 0.63f));
            Burst(canvasRoot, new Vector2(-120f, 60f), theme != null ? theme.primary : new Color(0.2f, 0.84f, 1f), 24);
            Burst(canvasRoot, new Vector2(120f, 60f), theme != null ? theme.secondary : new Color(0.69f, 0.36f, 1f), 24);
        }

        /// <summary>Petit burst pour un succes debloque.</summary>
        public static void AchievementBurst(RectTransform canvasRoot, Vector2 anchoredPos)
        {
            var theme = UITheme.Instance;
            Burst(canvasRoot, anchoredPos,
                theme != null ? theme.gold : new Color(1f, 0.79f, 0.3f), 28);
        }
    }
}
