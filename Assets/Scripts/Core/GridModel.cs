using System;

namespace BioDoku.Core
{
    /// <summary>
    /// Modele de grille pur C# (aucune dependance Unity).
    /// Contient les donnees des cellules et les regles de modification.
    /// </summary>
    public class GridModel : IGridView
    {
        private readonly CellData[,] _cells;

        public int Size { get; }

        /// <summary>Declenche (x, y, nouvelleValeur) a chaque modification reussie.</summary>
        public event Action<int, int, BioBase> CellChanged;

        public GridModel(int size)
        {
            if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));
            Size = size;
            _cells = new CellData[size, size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                _cells[x, y] = new CellData(x, y, BioBase.None, CellState.Empty);
        }

        private GridModel(CellData[,] cells)
        {
            _cells = cells;
            Size = cells.GetLength(0);
        }

        /// <summary>Construit un modele a partir d'un tableau de CellData (x = colonne, y = ligne).</summary>
        public static GridModel FromCells(CellData[,] cells)
        {
            return new GridModel(cells);
        }

        public CellData GetCell(int x, int y) => _cells[x, y];

        /// <summary>Vue en lecture seule pour les systemes de validation.</summary>
        public BioBase GetValue(int x, int y) => _cells[x, y].Value;

        public bool IsGiven(int x, int y) => _cells[x, y].IsLocked;

        /// <summary>
        /// Pose une valeur initiale (Given) ou restaure une progression.
        /// bypasse la regle "Given verrouille" : a n'utiliser qu'a l'initialisation.
        /// </summary>
        public void InitializeCell(int x, int y, BioBase value, CellState state)
        {
            var cell = _cells[x, y];
            cell.Value = value;
            cell.State = value == BioBase.None && state != CellState.Given ? CellState.Empty : state;
            _cells[x, y] = cell;
        }

        /// <summary>Retourne false si la case est verrouillee (Given).</summary>
        public bool TrySetValue(int x, int y, BioBase value)
        {
            var cell = _cells[x, y];
            if (cell.IsLocked) return false;

            cell.Value = value;
            cell.State = value == BioBase.None ? CellState.Empty : CellState.Editable;
            _cells[x, y] = cell;
            CellChanged?.Invoke(x, y, value);
            return true;
        }

        /// <summary>Fait cycler la valeur : vide -> A -> T -> C -> G -> vide. Ignore les cases Given.</summary>
        public void CycleValue(int x, int y)
        {
            if (_cells[x, y].IsLocked) return;
            TrySetValue(x, y, _cells[x, y].Value.NextInCycle());
        }

        /// <summary>Grille complete sous forme de tableau BioBase[size,size].</summary>
        public BioBase[,] ToArray()
        {
            var result = new BioBase[Size, Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                result[x, y] = _cells[x, y].Value;
            return result;
        }
    }
}
