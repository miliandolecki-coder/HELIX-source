using System;

namespace BioDoku.Core
{
    /// <summary>
    /// Puzzle genere proceduralement : solution complete + givens (0 = case cachee).
    /// Grille int : 0 = vide, 1..SymbolCount = symbole.
    /// </summary>
    public readonly struct GeneratedPuzzle
    {
        public readonly int Size;
        public readonly int SymbolCount;
        public readonly int[,] Solution;
        public readonly int[,] Givens;
        public readonly int RemovedCells;

        /// <summary>
        /// Liaisons ADN : paires (x1,y1)-(x2,y2) ou la case 2 doit contenir
        /// le complement de la case 1 (A-T, C-G). Vide = aucune liaison.
        /// </summary>
        public readonly (int x1, int y1, int x2, int y2)[] Links;

        public GeneratedPuzzle(int size, int symbolCount, int[,] solution, int[,] givens,
            int removedCells, (int x1, int y1, int x2, int y2)[] links = null)
        {
            Size = size;
            SymbolCount = symbolCount;
            Solution = solution;
            Givens = givens;
            RemovedCells = removedCells;
            Links = links ?? System.Array.Empty<(int, int, int, int)>();
        }
    }

    /// <summary>
    /// Generateur de puzzles HELIX.
    ///
    /// Etape 1 : genere une solution complete par backtracking avec ordre
    ///           aleatoire des candidats -> grande variete de grilles.
    /// Etape 2 : "creuse" la solution en retirant des cases tant que le
    ///           PuzzleSolver confirme qu'il reste exactement UNE solution.
    ///           Le nombre de cases retirees depend de la difficulte cible.
    ///
    /// La generation est deterministic par niveau : meme `level` + meme `seed`
    /// => meme puzzle (indispensable pour la sauvegarde et la reprise).
    /// </summary>
    public sealed class PuzzleGenerator
    {
        private readonly int _size;
        private readonly int _symbolCount;
        private readonly int _regionSize;
        private readonly PuzzleSolver _solver;
        private readonly int _baseSeed;
        private Random _rng;

        /// <summary>
        /// </summary>
        /// <param name="size">Taille de la grille.</param>
        /// <param name="symbolCount">Nombre de symboles (4 = A/T/C/G).</param>
        /// <param name="regionSize">Regions carrees optionnelles (0 = desactive ; 2 pour des blocs 2x2 sur 4x4).</param>
        /// <param name="seed">Graine de generation. Defaut : variation par niveau.</param>
        public PuzzleGenerator(int size = 4, int symbolCount = 4, int regionSize = 0, int seed = 0)
        {
            _size = size;
            _symbolCount = symbolCount;
            _regionSize = regionSize;
            _solver = new PuzzleSolver(size, regionSize, symbolCount);
            _baseSeed = seed;
            _rng = new Random(seed);
        }

        /// <summary>
        /// Genere un puzzle pour un niveau donne. La difficulte vient de
        /// DifficultyManager ; le RNG est re-amorce sur le niveau pour que
        /// le resultat soit reproductible.
        /// </summary>
        public GeneratedPuzzle Generate(int level)
        {
            // Re-amorcage deterministe : le puzzle depend uniquement du
            // niveau et de la graine de base (jamais de l'historique).
            _rng = new Random(unchecked((int)(level * 2654435761L) + _baseSeed));

            var profile = DifficultyManager.ForLevel(level);
            int targetRemoved = Math.Min(profile.RemovedCells, _size * _size - DifficultyManager.MinGivens);
            targetRemoved = Math.Max(0, targetRemoved);

            int[,] bestSolution = null;
            int[,] bestGivens = null;
            int bestRemoved = -1;

            // Quelques tentatives pour approcher la cible : la premiere grille
            // peut echouer a atteindre le nombre de cases retirees souhaite.
            // On conserve le meilleur candidat (le plus de cases retirees).
            for (int attempt = 0; attempt < 20; attempt++)
            {
                int[,] candidateSolution = GenerateSolution();
                int candidateRemoved = Carve(candidateSolution, targetRemoved, out int[,] candidateGivens);

                if (candidateRemoved > bestRemoved)
                {
                    bestSolution = candidateSolution;
                    bestGivens = candidateGivens;
                    bestRemoved = candidateRemoved;
                }
                if (bestRemoved >= targetRemoved) break;
            }

            if (bestSolution == null) // ne devrait jamais arriver (une solution complete existe toujours)
                throw new InvalidOperationException("Generation impossible.");

            // Liaisons ADN : toujours coherentes avec la solution choisie,
            // donc l'unicite du puzzle est preservee (regle plus stricte
            // deja satisfaite par la solution).
            var links = GenerateLinks(bestSolution, profile.LinkCount);

            return new GeneratedPuzzle(_size, _symbolCount, bestSolution, bestGivens, bestRemoved, links);
        }

        /// <summary>Solution complete et valide, generee par backtracking aleatoire.</summary>
        private int[,] GenerateSolution()
        {
            var grid = new int[_size, _size];
            Fill(grid, 0);
            return grid;
        }

        private bool Fill(int[,] grid, int position)
        {
            if (position == _size * _size) return true;

            int x = position % _size;
            int y = position / _size;

            // Candidats melanges : source principale de variete.
            var candidates = new int[_symbolCount];
            for (int i = 0; i < _symbolCount; i++) candidates[i] = i + 1;
            Shuffle(candidates);

            foreach (int v in candidates)
            {
                if (!IsValid(grid, x, y, v)) continue;
                grid[x, y] = v;
                if (Fill(grid, position + 1)) return true;
                grid[x, y] = 0;
            }
            return false;
        }

        private bool IsValid(int[,] grid, int x, int y, int v)
        {
            for (int i = 0; i < _size; i++)
            {
                if (grid[i, y] == v || grid[x, i] == v) return false;
            }
            if (_regionSize > 0)
            {
                int rx = x - x % _regionSize;
                int ry = y - y % _regionSize;
                for (int yy = ry; yy < ry + _regionSize; yy++)
                for (int xx = rx; xx < rx + _regionSize; xx++)
                    if (grid[xx, yy] == v) return false;
            }
            return true;
        }

        /// <summary>
        /// Retire des cases une par une (ordre aleatoire) en conservant
        /// l'unicite de la solution. S'arrete a targetRemoved ou quand le
        /// nombre minimal de cases donnees est atteint.
        /// </summary>
        private int Carve(int[,] solution, int targetRemoved, out int[,] givens)
        {
            givens = (int[,])solution.Clone();

            var cells = new (int x, int y)[_size * _size];
            int c = 0;
            for (int y = 0; y < _size; y++)
            for (int x = 0; x < _size; x++)
                cells[c++] = (x, y);
            Shuffle(cells);

            int removed = 0;
            // On retire au plus jusqu'a MinGivens cases donnees restantes.
            int maxRemovable = Math.Min(targetRemoved, _size * _size - DifficultyManager.MinGivens);

            foreach (var (x, y) in cells)
            {
                if (removed >= maxRemovable) break;

                int saved = givens[x, y];
                givens[x, y] = 0;

                // Unicite : exactement 1 solution (limit=2 pour arreter tot).
                if (_solver.CountSolutions(givens, limit: 2) == 1)
                {
                    removed++;
                }
                else
                {
                    givens[x, y] = saved; // rejet : on garde la case
                }
            }
            return removed;
        }

        /// <summary>
        /// Genere des liaisons ADN coherentes avec la solution : pour chaque
        /// liaison, la case 2 contient forcement le complement de la case 1
        /// (A-T, C-G). Paires uniques, cellules non reutilisees.
        /// Retourne moins que `count` si la grille ne le permet pas.
        /// </summary>
        private (int x1, int y1, int x2, int y2)[] GenerateLinks(int[,] solution, int count)
        {
            if (count <= 0) return System.Array.Empty<(int, int, int, int)>();

            var links = new System.Collections.Generic.List<(int, int, int, int)>();
            var usedPairs = new System.Collections.Generic.HashSet<long>();
            var usedCells = new System.Collections.Generic.HashSet<int>();
            int total = _size * _size;
            int attempts = 0;
            int maxAttempts = count * 60;

            while (links.Count < count && attempts < maxAttempts)
            {
                attempts++;
                int pos1 = _rng.Next(total);
                int x1 = pos1 % _size, y1 = pos1 / _size;
                if (usedCells.Contains(pos1)) continue;

                int comp = DNAConstraint.ComplementSymbol(solution[x1, y1]);
                if (comp == 0) continue;

                // Candidats : cases contenant le complement, hors pos1, non utilisees.
                var candidates = new System.Collections.Generic.List<int>();
                for (int y = 0; y < _size; y++)
                for (int x = 0; x < _size; x++)
                {
                    int pos = y * _size + x;
                    if (pos == pos1 || usedCells.Contains(pos)) continue;
                    if (solution[x, y] == comp) candidates.Add(pos);
                }
                if (candidates.Count == 0) continue;

                int pos2 = candidates[_rng.Next(candidates.Count)];
                long key = pos1 < pos2 ? (long)pos1 * total + pos2 : (long)pos2 * total + pos1;
                if (!usedPairs.Add(key)) continue;

                usedCells.Add(pos1);
                usedCells.Add(pos2);
                links.Add((x1, y1, pos2 % _size, pos2 / _size));
            }
            return links.ToArray();
        }

        private void Shuffle<T>(T[] array)
        {
            for (int i = array.Length - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                (array[i], array[j]) = (array[j], array[i]);
            }
        }
    }
}
