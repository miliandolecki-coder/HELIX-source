using System.Collections;
using UnityEngine;

namespace BioDoku.Audio
{
    /// <summary>Contextes musicaux : ambiance menu ou gameplay.</summary>
    public enum MusicContext
    {
        /// <summary>Musique des menus : Lo-Fi calme, volume effectif 40 %.</summary>
        Menu,
        /// <summary>Musique de jeu : plus legere, volume effectif 25 %.</summary>
        Gameplay,
    }

    /// <summary>
    /// Musique de fond : deux sources (menu / gameplay) avec crossfade.
    /// Les boucles sont seames (versions Loop du pack) et jouent en streaming.
    /// Volume effectif = AudioSettings.MusicVolume * gain du contexte
    /// (menu 0.40, gameplay 0.25) — les pourcentages demandes par design.
    /// </summary>
    public sealed class MusicManager : MonoBehaviour
    {
        private const float FadeDuration = 1.2f;
        private const float MenuGain = 0.40f;
        private const float GameplayGain = 0.25f;

        private static MusicManager _instance;

        private AudioSource _menuSource;
        private AudioSource _gameplaySource;
        private MusicContext _context = MusicContext.Menu;
        private Coroutine _fadeRoutine;

        public static MusicManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("MusicManager");
                    _instance = go.AddComponent<MusicManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        /// <summary>Contexte musical courant (pour l'UI debug).</summary>
        public MusicContext Current => _context;

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            _menuSource = CreateSource("Music_Menu");
            _gameplaySource = CreateSource("Music_Gameplay");

            var db = AudioManager.Instance.Db;
            if (db != null)
            {
                _menuSource.clip = db.musicMenu;
                _gameplaySource.clip = db.musicGameplay;
            }
        }

        private AudioSource CreateSource(string name)
        {
            var go = new GameObject(name, typeof(AudioSource));
            go.transform.SetParent(transform, false);
            var src = go.GetComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        /// <summary>Lance (ou conserve) la musique du contexte demande, avec crossfade.</summary>
        public void Play(MusicContext context)
        {
            // Source de l'ANCIEN contexte (capturee avant le changement).
            var from = _context == MusicContext.Menu ? _menuSource : _gameplaySource;
            _context = context;
            var to = context == MusicContext.Menu ? _menuSource : _gameplaySource;

            if (to.clip == null)
            {
                // Pas de piste pour ce contexte : on coupe simplement l'ancienne.
                if (from != null && from.isPlaying) from.Stop();
                return;
            }

            if (from == to)
            {
                // Meme contexte : relance si arretee, puis remonte au volume cible.
                if (!to.isPlaying)
                {
                    to.time = 0f;
                    to.Play();
                }
                if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
                _fadeRoutine = StartCoroutine(Crossfade(null, to));
                return;
            }

            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(Crossfade(from, to));
        }

        /// <summary>Volume cible effectif pour le contexte courant.</summary>
        public float TargetVolume =>
            (_context == MusicContext.Menu ? MenuGain : GameplayGain)
            * AudioSettings.MusicVolume
            * (AudioSettings.MusicMuted ? 0f : 1f);

        private AudioSource ActiveSource() =>
            _context == MusicContext.Menu ? _menuSource : _gameplaySource;

        /// <summary>Crossfade doux : la nouvelle piste monte, l'ancienne descend.</summary>
        private IEnumerator Crossfade(AudioSource from, AudioSource to)
        {
            float fromStart = from != null && from.isPlaying ? from.volume : 0f;
            float toStart = to.isPlaying ? to.volume : 0f;

            if (!to.isPlaying)
            {
                to.time = 0f;
                to.Play();
            }

            float t = 0f;
            while (t < FadeDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / FadeDuration);
                if (from != null) from.volume = Mathf.Lerp(fromStart, 0f, k);
                to.volume = Mathf.Lerp(toStart, TargetVolume, k);
                yield return null;
            }

            if (from != null && from != to) from.Stop();
            to.volume = TargetVolume;
            _fadeRoutine = null;
        }

        /// <summary>Rejoue la piste du contexte courant depuis le debut (outil debug).</summary>
        public void Replay()
        {
            var s = ActiveSource();
            if (s == null || s.clip == null) return;
            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            s.time = 0f;
            s.volume = 0f;
            s.Play();
            _fadeRoutine = StartCoroutine(Crossfade(null, s));
        }

        /// <summary>Appelee par les controles des Parametres : applique mute/volume immediatement.</summary>
        public void RefreshVolume()
        {
            var active = ActiveSource();
            if (active != null && active.isPlaying)
                active.volume = TargetVolume;
        }
    }
}
