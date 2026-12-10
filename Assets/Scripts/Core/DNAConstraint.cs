namespace BioDoku.Core
{
    /// <summary>
    /// Regle d'appariement ADN : A<->T et C<->G.
    ///
    /// Deux representations coexistent volontairement :
    /// - BioBase (gameplay, Cellules) : Adenine=1, Thymine=2, Cytosine=3, Guanine=4
    /// - int 1..4 (generateur/solver)   : meme ordre, pour rester pur C#
    ///
    /// Toute nouvelle contrainte biologique (ARN, CRISPR...) pourra etre
    /// ajoutee ici ou dans une classe voisine sans toucher au gameplay.
    /// </summary>
    public static class DNAConstraint
    {
        /// <summary>Complement d'un symbole int (1..4). Retourne 0 si invalide.</summary>
        public static int ComplementSymbol(int v)
        {
            switch (v)
            {
                case 1: return 2; // A -> T
                case 2: return 1; // T -> A
                case 3: return 4; // C -> G
                case 4: return 3; // G -> C
                default: return 0;
            }
        }

        /// <summary>Complement BioBase (A->T, T->A, C->G, G->C, None->None).</summary>
        public static BioBase Complement(BioBase b)
        {
            if (b == BioBase.None) return BioBase.None;
            return (BioBase)ComplementSymbol((int)b);
        }

        /// <summary>Vrai si b est le complement exige de a (cases liees satisfaites).</summary>
        public static bool AreComplement(BioBase a, BioBase b)
            => a != BioBase.None && b != BioBase.None && Complement(a) == b;
    }
}
