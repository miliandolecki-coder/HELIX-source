using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BioDoku.Audio
{
    /// <summary>
    /// Reglages audio persistes (PlayerPrefs — independant de la sauvegarde
    /// gameplay, aucune donnee de progression n'est touchee).
    /// </summary>
    public static class AudioSettings
    {
        private const string KeyMusicVol = "bd.musicVol";
        private const string KeySfxVol = "bd.sfxVol";
        private const string KeyMusicMute = "bd.musicMute";
        private const string KeySfxMute = "bd.sfxMute";

        /// <summary>Volume musique 0..1. Defaut 1.0 : le gain contexte (40 % menu / 25 % jeu) s'applique dans MusicManager.</summary>
        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(KeyMusicVol, 1f);
            set { PlayerPrefs.SetFloat(KeyMusicVol, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        /// <summary>Volume SFX 0..1. Defaut 1.0 : les gains par categorie (mixage) s'appliquent dans AudioManager.</summary>
        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(KeySfxVol, 1f);
            set { PlayerPrefs.SetFloat(KeySfxVol, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static bool MusicMuted
        {
            get => PlayerPrefs.GetInt(KeyMusicMute, 0) == 1;
            set { PlayerPrefs.SetInt(KeyMusicMute, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool SfxMuted
        {
            get => PlayerPrefs.GetInt(KeySfxMute, 0) == 1;
            set { PlayerPrefs.SetInt(KeySfxMute, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Texte de pourcentage pour l'UI.</summary>
        public static string Percent(float v) => $"{Mathf.RoundToInt(v * 100f)}%";
    }

    /// <summary>
    /// Point d'entree unique pour tous les effets sonores.
    /// Pool de AudioSources + anti-spam par SfxId (intervalle minimum).
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        private const int PoolSize = 12;
        private const float MinIntervalPerSfx = 0.07f; // anti-spam : 70 ms minimum entre deux occurrences identiques

        private static AudioManager _instance;

        private AudioDatabase _db;
        private readonly AudioSource[] _pool = new AudioSource[PoolSize];
        private readonly Dictionary<SfxId, float> _lastPlayed = new Dictionary<SfxId, float>();
        private int _nextSource;

        public static AudioManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("AudioManager");
                    _instance = go.AddComponent<AudioManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        /// <summary>Catalogue audio (null si la resource est absente — le jeu reste silencieux mais fonctionnel).</summary>
        public AudioDatabase Db => _db;

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            _db = Resources.Load<AudioDatabase>("Audio/AudioDatabase");

            for (int i = 0; i < PoolSize; i++)
            {
                var child = new GameObject($"Sfx_{i}", typeof(AudioSource));
                child.transform.SetParent(transform, false);
                var src = child.GetComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f; // 2D : UI et effets a l'ecran
                _pool[i] = src;
            }

            // Prechargement : decode les courts SFX en memoire des maintenant.
            if (_db != null)
                foreach (var e in _db.sfx)
                    if (e.clip != null) e.clip.LoadAudioData();
        }

        /// <summary>Joue un effet sonore (anti-spam + volumes/mute appliques).</summary>
        public void Play(SfxId id, float volumeScale = 1f)
        {
            if (AudioSettings.SfxMuted) return;
            if (_db == null) return;

            var clip = _db.GetClip(id);
            if (clip == null) return;

            // Anti-spam : meme son rejoue trop vite -> ignore.
            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(id, out float last) && now - last < MinIntervalPerSfx)
                return;
            _lastPlayed[id] = now;

            float gain = _db.GetGain(id) * AudioSettings.SfxVolume * volumeScale;
            if (gain <= 0.001f) return;

            var src = GetFreeSource();
            if (src == null) return; // pool sature : on abandonne plutot que couper un son en cours
            src.PlayOneShot(clip, Mathf.Clamp01(gain));
        }

        /// <summary>Joue un effet apres un delai (ex. recompense apres la fanfare de victoire).</summary>
        public void PlayDelayed(SfxId id, float delay)
        {
            if (delay <= 0f) { Play(id); return; }
            StartCoroutine(DelayedPlay(id, delay));
        }

        private IEnumerator DelayedPlay(SfxId id, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            Play(id);
        }

        /// <summary>Source libre : priorite a une source inactive, sinon round-robin.</summary>
        private AudioSource GetFreeSource()
        {
            for (int i = 0; i < PoolSize; i++)
            {
                int idx = (_nextSource + i) % PoolSize;
                if (!_pool[idx].isPlaying) { _nextSource = (idx + 1) % PoolSize; return _pool[idx]; }
            }
            var src = _pool[_nextSource];
            _nextSource = (_nextSource + 1) % PoolSize;
            src.Stop();
            return src;
        }
    }
}
