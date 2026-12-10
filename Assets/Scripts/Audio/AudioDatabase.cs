using System;
using System.Collections.Generic;
using UnityEngine;

namespace BioDoku.Audio
{
    /// <summary>
    /// Catalogue audio : references tous les clips du jeu.
    /// Reference par GUID dans Resources/Audio/AudioDatabase.asset —
    /// aucun chemin de fichier code en dur.
    /// </summary>
    public sealed class AudioDatabase : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public SfxId id;
            public AudioClip clip;
            /// <summary>Gain specifique du son (mixage) : 0.6 erreur, 0.7 UI, 0.9 victoire, 1.0 succes.</summary>
            [Range(0f, 1f)] public float gain = 1f;
        }

        [Header("Musique")]
        public AudioClip musicMenu;
        public AudioClip musicGameplay;

        [Header("Effets sonores")]
        public List<Entry> sfx = new List<Entry>();

        /// <summary>Clip associe a un SfxId (null si absent).</summary>
        public AudioClip GetClip(SfxId id)
        {
            for (int i = 0; i < sfx.Count; i++)
                if (sfx[i].id == id) return sfx[i].clip;
            return null;
        }

        /// <summary>Gain de mixage associe a un SfxId (1 si absent).</summary>
        public float GetGain(SfxId id)
        {
            for (int i = 0; i < sfx.Count; i++)
                if (sfx[i].id == id) return sfx[i].gain;
            return 1f;
        }
    }
}
