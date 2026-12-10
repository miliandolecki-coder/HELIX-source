using System;

namespace BioDoku.Core
{
    /// <summary>
    /// Les quatre bases azotees du jeu.
    /// None represente une case vide.
    /// </summary>
    public enum BioBase
    {
        None = 0,
        Adenine = 1,   // A
        Thymine = 2,   // T
        Cytosine = 3,  // C
        Guanine = 4    // G
    }

    public static class BioBaseExtensions
    {
        /// <summary>
        /// Mode ARN : le symbole Thymine (interne) s'affiche 'U' au lieu de 'T'.
        /// Positionne par GameManager selon le chapitre actif. Le cycle et les
        /// complements restent identiques (A-U, C-G = A-T, C-G).
        /// </summary>
        public static bool DisplayRna;

        /// <summary>Ordre de cycle pour le gameplay : vide -> A -> T -> C -> G -> vide.</summary>
        public static readonly BioBase[] CycleOrder = new[]
        {
            BioBase.None,
            BioBase.Adenine,
            BioBase.Thymine,
            BioBase.Cytosine,
            BioBase.Guanine
        };

        public static char ToSymbol(this BioBase value)
        {
            switch (value)
            {
                case BioBase.Adenine: return 'A';
                case BioBase.Thymine: return DisplayRna ? 'U' : 'T';
                case BioBase.Cytosine: return 'C';
                case BioBase.Guanine: return 'G';
                default: return '.';
            }
        }

        public static BioBase FromSymbol(char c)
        {
            switch (char.ToUpperInvariant(c))
            {
                case 'A': return BioBase.Adenine;
                case 'T':
                case 'U': return BioBase.Thymine; // U = thymine remplacee en ARN
                case 'C': return BioBase.Cytosine;
                case 'G': return BioBase.Guanine;
                default: return BioBase.None;
            }
        }

        /// <summary>Valeur suivante dans le cycle de jeu. None -> A -> T -> C -> G -> None.</summary>
        public static BioBase NextInCycle(this BioBase value)
        {
            int index = Array.IndexOf(CycleOrder, value);
            return CycleOrder[(index + 1) % CycleOrder.Length];
        }
    }
}
