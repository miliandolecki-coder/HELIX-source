using System;

namespace BioDoku.Core
{
    /// <summary>
    /// Solveur de puzzles par backtracking avec propagation de candidats (MRV).
    ///
    /// Independent de Unity et de BioBase : travaille sur des grilles int
    /// (0 = case vide, 1..N = symbole). Cela permet de supporter plus tard
    /// d'autres tailles (6x6, 9x9) et d'autres ensembles de symboles.
    ///
    /// Regles verifiees : unicite dans les lignes et colonnes, plus les regions
    /// carrees optionnelles (regionSize > 0 et taille divisible).
    /// </summary>
    public sealed class PuzzleSolver
    {
        private readonly int _size;
        private readonly int _regionSize;
        private readonly int _regionsPerRow;
        private readonly int _symbolCount;

        private int[,] _grid;
        private ulong[] _rowMask;
        private ulong[] _colMask;
        private ulong[] _regionMask;
        private int _limit;
        private int _nodes;
        private int _nodeBudget;

        /// <summary>
        /// </summary>
        /// <param name="size">Taille de la grille (cote).</param>
        /// <param name="regionSize">Taille des regions carrees ; 0 = desactive.</param>
        /// <param name="symbolCount">Nombre de symboles distincts (4 pour A/T/C/G).</param>
        public PuzzleSolver(int size, int regionSize = 0, int symbolCount = 4)
        {
            if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));
            if (symbolCount <= 0 || symbolCount > 8)
                throw new ArgumentOutOfRangeException(nameof(symbolCount), "8 symboles maximum (masque 64 bits).");

            _size = size;
            _regionSize = (regionSize > 0 && size % regionSize == 0) ? regionSize : 0;
            _regionsPerRow = _regionSize > 0 ? size / _regionSize : 0;
            _symbolCount = symbolCount;
        }

        /// <summary>
        /// Compte le nombre de solutions, en s'arretant des que `limit` est atteint.
        /// Retourne limit (ou plus) si le puzzle a au moins `limit` solutions.
        /// Un puzzle sans solution retourne 0.
        /// </summary>
        /// <param name="puzzle">Grille int : 0 = vide, 1..symbolCount = symbole.</param>
        /// <param name="limit">Seuil d'arret anticipé (2 suffit pour tester l'unicite).</param>
        /// <param name="maxNodes">Budget de noeuds de recherche (garde-fou mobile).</param>
        public int CountSolutions(int[,] puzzle, int limit = 2, int maxNodes = 200_000)
        {
            if (!TryLoad(puzzle)) return 0;

            _limit = limit;
            _nodes = 0;
            _nodeBudget = maxNodes;
            return Search();
        }

        /// <summary>Resout le puzzle et retourne la premiere solution trouvee.</summary>
        public bool TrySolve(int[,] puzzle, out int[,] solution)
        {
            solution = null;
            if (!TryLoad(puzzle)) return false;

            _limit = 1;
            _nodes = 0;
            _nodeBudget = 500_000;

            if (Search() == 0) return false;

            solution = (int[,])_grid.Clone();
            return true;
        }

        /// <summary>Charge la grille et calcule les masques d'unicite. False si les indices sont invalides.</summary>
        private bool TryLoad(int[,] puzzle)
        {
            if (puzzle == null || puzzle.GetLength(0) != _size || puzzle.GetLength(1) != _size)
                return false;

            _grid = (int[,])puzzle.Clone();
            _rowMask = new ulong[_size];
            _colMask = new ulong[_size];
            _regionMask = HasRegion ? new ulong[_regionsPerRow * _regionsPerRow] : new ulong[1];

            for (int y = 0; y < _size; y++)
            for (int x = 0; x < _size; x++)
            {
                int v = _grid[x, y];
                if (v < 0 || v > _symbolCount) return false;
                if (v == 0) continue;

                ulong bit = 1UL << v;
                if ((_rowMask[y] & bit) != 0 || (_colMask[x] & bit) != 0
                    || (HasRegion && (_regionMask[RegionIndex(x, y)] & bit) != 0))
                    return false; // indice invalide : doublon dans les donnees

                _rowMask[y] |= bit;
                _colMask[x] |= bit;
                if (HasRegion) _regionMask[RegionIndex(x, y)] |= bit;
            }
            return true;
        }

        private bool HasRegion => _regionSize > 0;

        private int RegionIndex(int x, int y)
            => (y / _regionSize) * _regionsPerRow + (x / _regionSize);

        private ulong FullMask
        {
            get
            {
                ulong mask = 0;
                for (int v = 1; v <= _symbolCount; v++) mask |= 1UL << v;
                return mask;
            }
        }

        /// <summary>Backtracking avec heuristique MRV (case la plus contrainte d'abord).</summary>
        private int Search()
        {
            if (++_nodes > _nodeBudget) return _limit; // budget depasse : on considere "assez de solutions"

            int bestX = -1, bestY = -1;
            ulong bestCandidates = 0;
            int bestCount = int.MaxValue;
            ulong full = FullMask;

            for (int y = 0; y < _size; y++)
            for (int x = 0; x < _size; x++)
            {
                if (_grid[x, y] != 0) continue;

                ulong candidates = ~( _rowMask[y] | _colMask[x]
                    | (HasRegion ? _regionMask[RegionIndex(x, y)] : 0UL)) & full;

                int count = PopCount(candidates);
                if (count == 0) return 0; // impasse : dead-end
                if (count < bestCount)
                {
                    bestCount = count;
                    bestX = x; bestY = y; bestCandidates = candidates;
                    if (count == 1) goto Found;
                }
            }

            if (bestX < 0) return 1; // aucune case vide : solution complete

        Found:
            int bx = bestX, by = bestY;
            ulong bits = bestCandidates;
            int solutions = 0;
            int regionIdx = HasRegion ? RegionIndex(bx, by) : -1;

            while (bits != 0)
            {
                int v = LowestBitIndex(bits);
                bits &= bits - 1;

                _grid[bx, by] = v;
                _rowMask[by] |= 1UL << v;
                _colMask[bx] |= 1UL << v;
                if (HasRegion) _regionMask[regionIdx] |= 1UL << v;

                solutions += Search();
                if (solutions >= _limit) return solutions;

                _rowMask[by] &= ~(1UL << v);
                _colMask[bx] &= ~(1UL << v);
                if (HasRegion) _regionMask[regionIdx] &= ~(1UL << v);
                _grid[bx, by] = 0;
            }
            return solutions;
        }

        private static int LowestBitIndex(ulong bits)
        {
            int index = 0;
            while ((bits & 1UL) == 0) { bits >>= 1; index++; }
            return index;
        }

        private static int PopCount(ulong bits)
        {
            int count = 0;
            while (bits != 0) { bits &= bits - 1; count++; }
            return count;
        }
    }
}
