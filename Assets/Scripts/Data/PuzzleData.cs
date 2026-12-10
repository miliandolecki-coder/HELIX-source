using System.Text;
using BioDoku.Core;
using UnityEngine;

namespace BioDoku.Data
{
    /// <summary>
    /// Definition d'un puzzle. ScriptableObject : ajouter un niveau = creer un asset,
    /// aucun code a modifier. Les assets sont charges depuis Resources/Puzzles.
    ///
    /// solution : grille complete, une chaine par ligne, caracteres A/T/C/G.
    /// givens   : meme format ; '.', ' ', '_' ou '0' = case masquee (modifiable).
    /// </summary>
    [CreateAssetMenu(fileName = "Puzzle", menuName = "HELIX/Puzzle", order = 0)]
    public class PuzzleData : ScriptableObject
    {
        [Tooltip("Identifiant unique du niveau, ex. ADN-001")]
        public string levelId = "ADN-000";

        [Tooltip("Nom affiche du niveau")]
        public string levelName = "Niveau";

        [Tooltip("Ordre d'affichage dans la progression (plus petit = avant)")]
        public int order;

        [Tooltip("Taille de la grille (4 pour le prototype)")]
        public int size = 4;

        [Tooltip("Taille d'une region carree. 0 = automatique (racine carree si possible)")]
        public int regionSize;

        [TextArea(4, 9)] public string[] solution;
        [TextArea(4, 9)] public string[] givens;

        [Tooltip("Liaisons ADN optionnelles : (x1,y1) doit contenir le complement de (x2,y2). Vide = aucune.")]
        public DNAAfterLink[] dnaLinks;

        /// <summary>Construit le modele de jeu initial (cases Given verrouillees).</summary>
        public GridModel CreateGrid()
        {
            ValidateData();
            var model = new GridModel(size);

            for (int y = 0; y < size; y++)
            {
                string row = GetRow(givens, y);
                for (int x = 0; x < size; x++)
                {
                    char c = x < row.Length ? row[x] : '.';
                    BioBase v = BioBaseExtensions.FromSymbol(c);
                    model.InitializeCell(x, y, v, v == BioBase.None ? CellState.Empty : CellState.Given);
                }
            }
            return model;
        }

        /// <summary>Grille solution complete sous forme de BioBase[size,size].</summary>
        public BioBase[,] GetSolutionGrid()
        {
            ValidateData();
            var grid = new BioBase[size, size];
            for (int y = 0; y < size; y++)
            {
                string row = GetRow(solution, y);
                for (int x = 0; x < size; x++)
                {
                    char c = x < row.Length ? row[x] : '.';
                    grid[x, y] = BioBaseExtensions.FromSymbol(c);
                }
            }
            return grid;
        }

        public bool IsSolvedBy(GridModel model)
        {
            var sol = GetSolutionGrid();
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                if (model.GetValue(x, y) != sol[x, y])
                    return false;
            return true;
        }

        /// <summary>
        /// Verification des liaisons ADN : chaque paire doit contenir des
        /// bases complementaires (A-T, C-G). Sans liaison, retourne true
        /// (100% compatible avec les anciens puzzles).
        /// </summary>
        public bool LinksSatisfied(GridModel model)
        {
            if (dnaLinks == null || dnaLinks.Length == 0) return true;
            if (model == null || model.Size != size) return false;

            foreach (var link in dnaLinks)
            {
                if (!InBounds(link.x1, link.y1) || !InBounds(link.x2, link.y2))
                    return false;
                BioBase a = model.GetValue(link.x1, link.y1);
                BioBase b = model.GetValue(link.x2, link.y2);
                if (!DNAConstraint.AreComplement(a, b))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Victoire complete : grille identique a la solution (lignes et
        /// colonnes respectees par construction) ET toutes les liaisons
        /// ADN satisfaites.
        /// </summary>
        public bool ValidateComplete(GridModel model)
            => IsSolvedBy(model) && LinksSatisfied(model);

        private bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < size && y < size;

        private static string GetRow(string[] rows, int y)
        {
            return rows != null && y < rows.Length && rows[y] != null ? rows[y] : string.Empty;
        }

        /// <summary>Verification basique de coherence des donnees (appelee a la creation de grille).</summary>
        public void ValidateData()
        {
            var sb = new StringBuilder();
            if (solution == null || solution.Length != size)
                sb.AppendLine($"[{name}] 'solution' doit contenir {size} lignes.");
            if (givens == null || givens.Length != size)
                sb.AppendLine($"[{name}] 'givens' doit contenir {size} lignes.");

            for (int y = 0; y < size && solution != null && y < solution.Length; y++)
                CheckRow(solution[y], size, "solution", y, sb);
            for (int y = 0; y < size && givens != null && y < givens.Length; y++)
                CheckRow(givens[y], size, "givens", y, sb);

            if (sb.Length > 0)
            {
                Debug.LogError(sb.ToString());
            }
        }

        private static void CheckRow(string row, int size, string field, int y, StringBuilder sb)
        {
            if (row == null || row.Length < size)
            {
                sb.AppendLine($"[{field}] ligne {y} trop courte ({row?.Length ?? 0} < {size}).");
                return;
            }
            for (int x = 0; x < size; x++)
            {
                char c = char.ToUpperInvariant(row[x]);
                bool ok = c == 'A' || c == 'T' || c == 'C' || c == 'G'
                       || c == '.' || c == '_' || c == '0' || c == ' ';
                if (!ok)
                    sb.AppendLine($"[{field}] ligne {y} col {x}: caractere invalide '{row[x]}' (attendu A/T/C/G ou .)");
            }
        }
    }
}
