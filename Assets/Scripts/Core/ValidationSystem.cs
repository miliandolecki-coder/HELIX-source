using System.Collections.Generic;

namespace BioDoku.Core
{
    /// <summary>Vue minimale d'une grille, suffisante pour valider sans dependance au modele concret.</summary>
    public interface IGridView
    {
        int Size { get; }
        BioBase GetValue(int x, int y);
    }

    public enum IssueKind
    {
        DuplicateInRow,
        DuplicateInColumn,
        DuplicateInRegion
    }

    /// <summary>Une anomalie detectee a une position donnee.</summary>
    public readonly struct CellIssue
    {
        public readonly int X;
        public readonly int Y;
        public readonly IssueKind Kind;

        public CellIssue(int x, int y, IssueKind kind)
        {
            X = x;
            Y = y;
            Kind = kind;
        }
    }

    /// <summary>
    /// Regle de validation. Toute nouvelle regle (contraintes biologiques, ADN,
    /// paires complementaires, etc.) s'implemente via cette interface.
    /// </summary>
    public interface IGridRule
    {
        IReadOnlyList<CellIssue> Validate(IGridView grid);
    }

    /// <summary>
    /// Regle classique : pas de doublon dans les lignes, colonnes et regions
    /// carrees (blocs). regionSize = 0 => deduction automatique (racine carree
    /// si la taille est un carre parfait, sinon regions desactivees).
    /// </summary>
    public sealed class UniquenessRule : IGridRule
    {
        private readonly int _forcedRegionSize;

        public UniquenessRule(int regionSize = 0)
        {
            _forcedRegionSize = regionSize;
        }

        public IReadOnlyList<CellIssue> Validate(IGridView grid)
        {
            var issues = new List<CellIssue>();
            int size = grid.Size;

            // Lignes
            for (int y = 0; y < size; y++)
                CollectDuplicates(grid, (x, yy) => yy == y, IssueKind.DuplicateInRow, issues);

            // Colonnes
            for (int x = 0; x < size; x++)
                CollectDuplicates(grid, (xx, y) => xx == x, IssueKind.DuplicateInColumn, issues);

            // Regions carrees
            int region = _forcedRegionSize > 0 ? _forcedRegionSize : ResolveRegionSize(size);
            if (region > 0 && size % region == 0)
            {
                for (int ry = 0; ry < size; ry += region)
                for (int rx = 0; rx < size; rx += region)
                {
                    int ox = rx, oy = ry;
                    CollectDuplicates(grid,
                        (x, y) => x >= ox && x < ox + region && y >= oy && y < oy + region,
                        IssueKind.DuplicateInRegion, issues);
                }
            }

            return issues;
        }

        private static int ResolveRegionSize(int size)
        {
            // NOTE : pour les tailles non carrees (ex. 6x6 facon Meowdoku),
            // il faudra remplacer cette logique par des regions explicites
            // definies dans PuzzleData.
            int root = (int)System.Math.Sqrt(size);
            return root * root == size ? root : 0;
        }

        private static void CollectDuplicates(IGridView grid, System.Func<int, int, bool> inGroup,
            IssueKind kind, List<CellIssue> issues)
        {
            int size = grid.Size;
            var seen = new Dictionary<BioBase, List<int>>();

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                if (!inGroup(x, y)) continue;
                BioBase v = grid.GetValue(x, y);
                if (v == BioBase.None) continue;

                if (!seen.TryGetValue(v, out var positions))
                {
                    positions = new List<int>();
                    seen[v] = positions;
                }
                positions.Add(y * size + x);
            }

            foreach (var kv in seen)
            {
                if (kv.Value.Count > 1)
                    foreach (int pos in kv.Value)
                        issues.Add(new CellIssue(pos % size, pos / size, kind));
            }
        }
    }

    /// <summary>
    /// Systeme de validation extensible : aggregat des IGridRule actives.
    /// Pour ajouter une regle, il suffit de l'ajouter a la liste des regles.
    /// </summary>
    public sealed class ValidationSystem
    {
        private readonly List<IGridRule> _rules;

        public ValidationSystem(IEnumerable<IGridRule> rules = null)
        {
            _rules = rules != null
                ? new List<IGridRule>(rules)
                : new List<IGridRule> { new UniquenessRule() };
        }

        public IReadOnlyList<CellIssue> GetIssues(IGridView grid)
        {
            var all = new List<CellIssue>();
            foreach (var rule in _rules)
                all.AddRange(rule.Validate(grid));
            return all;
        }

        public bool HasErrors(IGridView grid) => GetIssues(grid).Count > 0;

        /// <summary>Victoire = grille complete (aucune case vide) et sans erreur.</summary>
        public bool IsSolved(IGridView grid)
        {
            for (int y = 0; y < grid.Size; y++)
            for (int x = 0; x < grid.Size; x++)
                if (grid.GetValue(x, y) == BioBase.None)
                    return false;
            return !HasErrors(grid);
        }
    }
}
