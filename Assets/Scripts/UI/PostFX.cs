using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BioDoku.UI
{
    /// <summary>
    /// Active le post-processing URP (Bloom) au runtime :
    /// - Volume global avec un profil Bloom cree dynamiquement (reglages moderes)
    /// - renderPostProcessing active sur la camera principale
    /// Aucun asset a configurer : tout est construit en code.
    /// </summary>
    public static class PostFX
    {
        private static bool _applied;

        /// <summary>Applique le Bloom modere. Idempotent, safe a appeler plusieurs fois.</summary>
        public static void ApplyBloom()
        {
            if (_applied) return;
            _applied = true;

            var theme = UITheme.Instance;

            // Profil cree a l'execution : reglages moderes, lisibles sur mobile.
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.35f);
            bloom.threshold.Override(1.0f);
            bloom.scatter.Override(0.55f);
            bloom.tint.Override(Color.white);

            var volumeGO = new GameObject("GlobalPostFX", typeof(Volume));
            var volume = volumeGO.GetComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;
            volume.sharedProfile = profile;

            // Active le post-processing sur la camera (URP).
            var cam = Camera.main;
            if (cam != null)
            {
                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null) data.renderPostProcessing = true;
            }
        }
    }
}
