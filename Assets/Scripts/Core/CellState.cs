namespace BioDoku.Core
{
    /// <summary>
    /// Etat d'une case :
    /// - Empty   : modifiable, sans valeur (vide)
    /// - Editable: modifiable, contient une valeur posee par le joueur
    /// - Given   : pre-remplie, verrouillee (impossible a modifier)
    /// </summary>
    public enum CellState
    {
        Empty = 0,
        Editable = 1,
        Given = 2
    }

    /// <summary>
    /// Donnee pure d'une cellule (aucune dependance Unity).
    /// </summary>
    public struct CellData
    {
        public int X;
        public int Y;
        public BioBase Value;
        public CellState State;

        public CellData(int x, int y, BioBase value, CellState state)
        {
            X = x;
            Y = y;
            Value = value;
            State = state;
        }

        /// <summary>Une case Given est verrouillee ; Empty et Editable sont modifiables.</summary>
        public bool IsLocked => State == CellState.Given;
        public bool IsEmpty => Value == BioBase.None;
    }
}
