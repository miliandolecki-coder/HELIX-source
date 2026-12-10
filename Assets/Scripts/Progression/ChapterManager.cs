using System.Collections.Generic;
using UnityEngine;

namespace BioDoku.Progression
{
    /// <summary>
    /// Gere les chapitres : liste, plages de niveaux, etat de deblocage.
    /// Source : ChapterDatabase (Resources) ou liste par defaut.
    /// Pour ajouter un chapitre : ajouter une entree dans l'asset, rien d'autre.
    /// </summary>
    public sealed class ChapterManager
    {
        private const string DatabasePath = "Progression/ChapterDatabase";

        private readonly List<ChapterDefinition> _chapters = new List<ChapterDefinition>();

        public int Count => _chapters.Count;
        public ChapterDefinition this[int i] => _chapters[i];

        public ChapterManager()
        {
            var db = Resources.Load<ChapterDatabase>(DatabasePath);
            if (db != null && db.chapters != null && db.chapters.Length > 0)
            {
                _chapters.AddRange(db.chapters);
            }
            else
            {
                // Defauts si l'asset est absent : memes chapitres que ChapterDatabase.
                _chapters.Add(new ChapterDefinition { chapterId = "CH-01", displayName = "ADN Fondamental", firstLevel = 1,  lastLevel = 20  });
                _chapters.Add(new ChapterDefinition { chapterId = "CH-02", displayName = "Réplication",      firstLevel = 21, lastLevel = 40  });
                _chapters.Add(new ChapterDefinition { chapterId = "CH-03", displayName = "ARN",              firstLevel = 41, lastLevel = 60  });
                _chapters.Add(new ChapterDefinition { chapterId = "CH-04", displayName = "Mutation",         firstLevel = 61, lastLevel = 80  });
            }
        }

        /// <summary>Chapitre contenant le niveau (1-based). -1 si hors plages.</summary>
        public int IndexOfLevel(int level)
        {
            for (int i = 0; i < _chapters.Count; i++)
                if (level >= _chapters[i].firstLevel && level <= _chapters[i].lastLevel)
                    return i;
            return -1;
        }

        /// <summary>
        /// Chapitre debloque si :
        /// - i < unlockedChapterCount (override/debug), ou
        /// - c'est le premier chapitre, ou
        /// - le dernier niveau du chapitre precedent est termine
        ///   (completedCount >= lastLevel du chapitre precedent).
        /// </summary>
        public bool IsUnlocked(int chapterIndex, PlayerProgressData data)
        {
            if (chapterIndex < 0 || chapterIndex >= _chapters.Count) return false;
            if (chapterIndex < data.unlockedChapterCount) return true;
            if (chapterIndex == 0) return true;
            var ch = _chapters[chapterIndex];
            if (ch.requiredCompleted >= 0)
                return data.completedCount >= ch.requiredCompleted;
            return data.completedCount >= _chapters[chapterIndex - 1].lastLevel;
        }

        /// <summary>Niveaux termines dans ce chapitre (0..taille du chapitre).</summary>
        public int LevelsCompletedIn(int chapterIndex, PlayerProgressData data)
        {
            if (chapterIndex < 0 || chapterIndex >= _chapters.Count) return 0;
            var ch = _chapters[chapterIndex];
            int done = data.completedCount - (ch.firstLevel - 1);
            return Mathf.Clamp(done, 0, ch.lastLevel - ch.firstLevel + 1);
        }

        public int ChapterSize(int chapterIndex)
            => chapterIndex >= 0 && chapterIndex < _chapters.Count
                ? _chapters[chapterIndex].lastLevel - _chapters[chapterIndex].firstLevel + 1
                : 0;
    }
}
