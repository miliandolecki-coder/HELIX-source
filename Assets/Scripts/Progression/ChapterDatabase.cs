using System;
using UnityEngine;

namespace BioDoku.Progression
{
    /// <summary>Definition d'un chapitre : plage de niveaux (1-based, inclusive).</summary>
    [Serializable]
    public class ChapterDefinition
    {
        public string chapterId = "CH-01";
        public string displayName = "Chapitre";
        public int firstLevel = 1;
        public int lastLevel = 20;

        /// <summary>Chapitre en mode ARN : le symbole T s'affiche U (A-U, C-G).</summary>
        public bool rnaMode;

        /// <summary>Override de deblocage (completedCount requis). -1 = regle par defaut (chapitre precedent termine).</summary>
        public int requiredCompleted = -1;
    }

    /// <summary>
    /// Base de donnees des chapitres — ScriptableObject modifiable dans
    /// l'Inspector. Asset attendu : Resources/Progression/ChapterDatabase.asset
    /// Ajouter un chapitre = ajouter une entree dans le tableau, aucun code.
    /// </summary>
    [CreateAssetMenu(fileName = "ChapterDatabase", menuName = "HELIX/Chapter Database", order = 2)]
    public class ChapterDatabase : ScriptableObject
    {
        public ChapterDefinition[] chapters =
        {
            new ChapterDefinition { chapterId = "CH-01", displayName = "ADN Fondamental", firstLevel = 1,  lastLevel = 20  },
            new ChapterDefinition { chapterId = "CH-02", displayName = "Réplication",      firstLevel = 21, lastLevel = 40  },
            new ChapterDefinition { chapterId = "CH-03", displayName = "ARN",              firstLevel = 41, lastLevel = 60  },
            new ChapterDefinition { chapterId = "CH-04", displayName = "Mutation",         firstLevel = 61, lastLevel = 80  }
        };
    }
}
