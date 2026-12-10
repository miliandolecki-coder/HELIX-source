using System;
using System.Collections.Generic;
using BioDoku.Progression;
using UnityEngine;

namespace BioDoku.Codex
{
    /// <summary>
    /// Gestionnaire du Codex Scientifique : catalogue (ScriptableObjects),
    /// deblocage automatique par progression, dates de deblocage,
    /// persistance dans PlayerProgressData.
    /// </summary>
    public sealed class CodexManager
    {
        private readonly PlayerProgressManager _progress;
        private static readonly List<CodexEntryData> Empty = new List<CodexEntryData>();

        /// <summary>Toutes les fiches du codex (ordre de la base de donnees).</summary>
        public IReadOnlyList<CodexEntryData> Entries { get; }

        /// <summary>Levee quand une fiche vient d'etre debloquee.</summary>
        public event Action CodexChanged;

        public CodexManager(PlayerProgressManager progress)
        {
            _progress = progress;
            var db = Resources.Load<CodexDatabase>("Codex/CodexDatabase");
            Entries = db != null ? db.entries : Empty;
            Debug.Log($"Codex database loaded : {Entries.Count} fiches");
        }

        /// <summary>Verifie les conditions de deblocage (a appeler au boot et apres chaque niveau).</summary>
        public void EnsureUnlocks()
        {
            bool changed = false;
            int completed = _progress.Data.completedCount;
            string today = DateTime.Now.ToString("yyyy-MM-dd");

            foreach (var entry in Entries)
            {
                if (entry == null || IsUnlocked(entry.id)) continue;
                if (entry.unlockLevel > completed) continue;

                Debug.Log("Codex entry loaded : " + entry.id);
                _progress.Data.codexUnlocks.Add(new CodexUnlockRecord { id = entry.id, date = today });
                changed = true;
            }

            if (changed)
            {
                _progress.Save.Save();
                CodexChanged?.Invoke();
            }
        }

        public bool IsUnlocked(string id) => UnlockDate(id) != null;

        /// <summary>Date de deblocage ("yyyy-MM-dd") ou null si verrouillee.</summary>
        public string UnlockDate(string id)
        {
            for (int i = 0; i < _progress.Data.codexUnlocks.Count; i++)
                if (_progress.Data.codexUnlocks[i].id == id)
                    return _progress.Data.codexUnlocks[i].date;
            return null;
        }

        /// <summary>Entree correspondant a un id (null si inconnue).</summary>
        public CodexEntryData Find(string id)
        {
            for (int i = 0; i < Entries.Count; i++)
                if (Entries[i] != null && Entries[i].id == id) return Entries[i];
            return null;
        }

        /// <summary>Nombre de fiches debloquees.</summary>
        public int UnlockedCount
        {
            get
            {
                int n = 0;
                foreach (var e in Entries) if (e != null && IsUnlocked(e.id)) n++;
                return n;
            }
        }

        /// <summary>Action debug : debloque immediatement une fiche (sauvegarde la date du jour).</summary>
        public void DebugUnlock(string id)
        {
            var entry = Find(id);
            if (entry == null || IsUnlocked(id)) return;
            _progress.Data.codexUnlocks.Add(new CodexUnlockRecord
            {
                id = id,
                date = DateTime.Now.ToString("yyyy-MM-dd")
            });
            _progress.Save.Save();
            CodexChanged?.Invoke();
        }
    }
}
