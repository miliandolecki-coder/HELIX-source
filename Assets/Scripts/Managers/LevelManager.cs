using System.Collections.Generic;
using BioDoku.Core;
using BioDoku.Data;
using UnityEngine;

namespace BioDoku.Managers
{
    /// <summary>
    /// Fournit les puzzles a la demande : le numero de niveau determine
    /// uniquement la difficulte, le puzzle est genere proceduralement.
    /// Aucun puzzle n'est sauvegarde : seule la progression l'est.
    ///
    /// La generation est deterministic par niveau (graine = niveau), donc
    /// un niveau donne produit toujours le meme puzzle : la sauvegarde de
    /// progression (inProgressValues) reste coherente apres redemarrage.
    /// </summary>
    public sealed class LevelManager
    {
        /// <summary>Symboles affiches pour les valeurs 1..N (extensible : futur alphabet).</summary>
        private static readonly char[] Symbols = { 'A', 'T', 'C', 'G' };

        private readonly PuzzleGenerator _generator;
        private readonly Dictionary<int, PuzzleData> _cache = new Dictionary<int, PuzzleData>();
        private readonly Queue<int> _cacheOrder = new Queue<int>();
        private const int CacheCapacity = 8;

        /// <summary>Logs de debug : niveau, difficulte, cases retirees, temps, validation.</summary>
        public bool Verbose = Debug.isDebugBuild || Application.isEditor;

        /// <summary>
        /// Optionnel : predicate (niveau 1-based) -> true si le puzzle doit
        /// etre genere en mode ARN (levelId ARN-xxx, nom suffixe "ARN").
        /// Injectee par GameManager depuis les chapitres rnaMode.
        /// </summary>
        public System.Func<int, bool> RnaLevel;

        /// <summary>Leve quand un puzzle est reellement genere (cache miss).</summary>
        public event System.Action PuzzleGenerated;

        /// <param name="worldSeed">Graine de base : changer pour une autre "version" du jeu.</param>
        public LevelManager(int size = 4, int symbolCount = 4, int regionSize = 0, int worldSeed = 1)
        {
            _generator = new PuzzleGenerator(size, symbolCount, regionSize, worldSeed);
        }

        /// <summary>
        /// Retourne le PuzzleData du niveau (index 0-based, comme PuzzleManager).
        /// Le niveau affiche est index+1 (ADN-001 = index 0).
        /// </summary>
        public PuzzleData GetLevel(int levelIndex)
        {
            if (_cache.TryGetValue(levelIndex, out var cached))
                return cached;

            int level = levelIndex + 1;
            var profile = DifficultyManager.ForLevel(level);

            var watch = System.Diagnostics.Stopwatch.StartNew();
            var generated = _generator.Generate(level);
            watch.Stop();

            var data = ScriptableObject.CreateInstance<PuzzleData>();
            data.hideFlags = HideFlags.HideAndDontSave;
            bool rna = RnaLevel != null && RnaLevel(level);
            string pfx = rna ? "ARN" : "ADN";
            data.name = $"{pfx}-{level:D3}";
            data.levelId = $"{pfx}-{level:D3}";
            data.levelName = $"Niveau {level} — {profile.Label}{(rna ? " · ARN" : string.Empty)}";
            data.order = level;
            data.size = generated.Size;
            data.regionSize = 0;
            data.solution = ToRows(generated.Solution);
            data.givens = ToRows(generated.Givens);
            data.dnaLinks = ToLinks(generated.Links);

            Cache(levelIndex, data);
            PuzzleGenerated?.Invoke();

            if (Verbose)
            {
                // Validation finale : le solver confirme l'unicite de la solution.
                int solutions = new PuzzleSolver(generated.Size)
                    .CountSolutions(generated.Givens, limit: 2);
                UnityEngine.Debug.Log(
                    $"[LevelManager] {data.levelId} | difficulte={profile.Label} " +
                    $"(| retirees={generated.RemovedCells}/{profile.RemovedCells} cible) " +
                    $"| liens={generated.Links.Length} [{LinksToString(generated.Links)}] " +
                    $"| temps={watch.ElapsedMilliseconds} ms | solutions={solutions} " +
                    $"| {(solutions == 1 ? "OK" : "INVALIDE")}");
            }

            return data;
        }

        private void Cache(int levelIndex, PuzzleData data)
        {
            if (_cache.Count >= CacheCapacity)
            {
                int oldest = _cacheOrder.Dequeue();
                if (_cache.Remove(oldest)) { /* libere */ }
            }
            _cache[levelIndex] = data;
            _cacheOrder.Enqueue(levelIndex);
        }

        /// <summary>Convertit les liaisons generees (int) en DNAAfterLink (PuzzleData).</summary>
        private static DNAAfterLink[] ToLinks((int x1, int y1, int x2, int y2)[] links)
        {
            if (links == null || links.Length == 0) return null;
            var result = new DNAAfterLink[links.Length];
            for (int i = 0; i < links.Length; i++)
            {
                var l = links[i];
                result[i] = new DNAAfterLink(l.x1, l.y1, l.x2, l.y2);
            }
            return result;
        }

        private static string LinksToString((int x1, int y1, int x2, int y2)[] links)
        {
            if (links == null || links.Length == 0) return "-";
            var parts = new string[links.Length];
            for (int i = 0; i < links.Length; i++)
            {
                var l = links[i];
                parts[i] = $"({l.x1},{l.y1})-({l.x2},{l.y2})";
            }
            return string.Join(" ", parts);
        }

        /// <summary>Convertit une grille int en lignes de caracteres symboles (0 -> '.').</summary>
        private static string[] ToRows(int[,] grid)
        {
            int size = grid.GetLength(0);
            var rows = new string[size];
            for (int y = 0; y < size; y++)
            {
                var chars = new char[size];
                for (int x = 0; x < size; x++)
                {
                    int v = grid[x, y];
                    chars[x] = v == 0 ? '.' : Symbols[v - 1];
                }
                rows[y] = new string(chars);
            }
            return rows;
        }
    }
}
