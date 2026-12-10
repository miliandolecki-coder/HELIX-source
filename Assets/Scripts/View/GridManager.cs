using BioDoku.Core;
using BioDoku.Data;
using UnityEngine;
using UnityEngine.UI;

namespace BioDoku.View
{
    /// <summary>
    /// Construit et maintient la vue grille (les Cell) a partir d'un GridModel.
    /// Ecoute CellChanged pour rafraichir l'affichage ; relaie les clics.
    /// </summary>
    public class GridManager : MonoBehaviour
    {
        private Cell[,] _cells;
        private Vector2[,] _cellCenters;
        private GridModel _model;
        private readonly System.Collections.Generic.List<GameObject> _linkObjects =
            new System.Collections.Generic.List<GameObject>();

        /// <summary>Mode debug : log les positions calculees de chaque liaison.</summary>
        private bool? _debugLinks;
        public bool DebugLinks
        {
            get
            {
                _debugLinks ??= Debug.isDebugBuild || Application.isEditor;
                return _debugLinks.Value;
            }
            set => _debugLinks = value;
        }

        /// <summary>Clique sur une case (coordonnees x, y).</summary>
        public event System.Action<int, int> CellClicked;

        /// <summary>Taille en pixels de la grille construite.</summary>
        public float GridPixelSize { get; private set; }

        /// <summary>
        /// Construit (ou reconstruit) la grille pour le modele donne.
        /// links : liaisons ADN optionnelles, affichees comme de simples
        /// lignes de test (a remplacer par de vrais visuels plus tard).
        /// </summary>
        public void BuildGrid(GridModel model, Transform parent, float gridPixelSize,
            DNAAfterLink[] links = null)
        {
            Clear();
            _model = model;
            GridPixelSize = gridPixelSize;
            int size = model.Size;
            float cellSize = gridPixelSize / size;

            _cells = new Cell[size, size];
            _cellCenters = new Vector2[size, size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var cell = Cell.Create(parent, x, y, cellSize);
                var rt = (RectTransform)cell.transform;
                rt.anchoredPosition = new Vector2(
                    (x - (size - 1) * 0.5f) * cellSize,
                    ((size - 1) * 0.5f - y) * cellSize);

                var data = model.GetCell(x, y);
                cell.SetData(data);
                cell.Clicked += OnCellClicked;
                _cells[x, y] = cell;
                _cellCenters[x, y] = GetCellCenter(cell, parent);
            }

            BuildLinks(parent, links, cellSize, size);
            model.CellChanged += OnModelChanged;
        }

        /// <summary>Reapplique les couleurs du theme courant sur toutes les cellules (boutique).</summary>
        public void RefreshColors()
        {
            if (_cells == null) return;
            for (int y = 0; y < _cells.GetLength(0); y++)
            for (int x = 0; x < _cells.GetLength(1); x++)
                _cells[x, y]?.RefreshTheme();
        }

        /// <summary>AFFICHE DE TEST : ligne simple entre les centres REELS des cases liees.</summary>
        private void BuildLinks(Transform parent, DNAAfterLink[] links, float cellSize, int size)
        {
            if (links == null || links.Length == 0 || _cellCenters == null) return;

            for (int i = 0; i < links.Length; i++)
            {
                var link = links[i];
                if (!InBounds(link.x1, link.y1, size) || !InBounds(link.x2, link.y2, size))
                {
                    Debug.LogWarning($"[DNA] liaison {i} hors limites : ({link.x1},{link.y1})->({link.x2},{link.y2})");
                    continue;
                }

                // Centres reels des cellules (pivot-independent), dans l'espace
                // local du parent — la meme convention que anchoredPosition.
                Vector2 a = _cellCenters[link.x1, link.y1];
                Vector2 b = _cellCenters[link.x2, link.y2];
                Vector2 delta = b - a;
                float distance = delta.magnitude;
                if (distance <= 0f) continue;
                float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                Vector2 mid = (a + b) * 0.5f;

                if (DebugLinks)
                    Debug.Log($"[DNA] lien {i} : source=({link.x1},{link.y1}) -> {a} | " +
                              $"dest=({link.x2},{link.y2}) -> {b} | milieu={mid} | " +
                              $"distance={distance:F1} angle={angle:F1}");

                var go = new GameObject($"DNA_Link_{i}", typeof(RectTransform), typeof(Image));
                var rt = (RectTransform)go.transform;
                rt.SetParent(parent, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = mid;
                // La ligne s'arrete aux centres : elle ne depasse jamais les cases.
                rt.sizeDelta = new Vector2(distance, 6f);
                rt.localRotation = Quaternion.Euler(0f, 0f, angle);

                var image = go.GetComponent<Image>();
                image.color = new Color(0.15f, 0.65f, 0.9f, 0.6f);
                image.raycastTarget = false; // ne bloque pas les clics sur les cases

                _linkObjects.Add(go);
            }
        }

        /// <summary>
        /// Centre geometrique reel d'une cellule dans l'espace local du parent,
        /// calcule depuis son RectTransform (independant du pivot et des ancres).
        /// </summary>
        private static Vector2 GetCellCenter(Cell cell, Transform parent)
        {
            var crt = (RectTransform)cell.transform;
            Vector3 worldCenter = crt.TransformPoint(crt.rect.center);
            return parent.InverseTransformPoint(worldCenter);
        }

        private static bool InBounds(int x, int y, int size)
            => x >= 0 && y >= 0 && x < size && y < size;

        public void Clear()
        {
            if (_model != null)
                _model.CellChanged -= OnModelChanged;

            foreach (var linkObj in _linkObjects)
                if (linkObj != null) Destroy(linkObj);
            _linkObjects.Clear();

            if (_cells != null)
                foreach (var cell in _cells)
                    if (cell != null)
                    {
                        cell.Clicked -= OnCellClicked;
                        Destroy(cell.gameObject);
                    }
            _cells = null;
            _cellCenters = null;
            _model = null;
        }

        private static long IssueKey(int x, int y) => ((long)y << 32) | (uint)x;

        private void OnCellClicked(Cell cell) => CellClicked?.Invoke(cell.X, cell.Y);

        private void OnModelChanged(int x, int y, BioBase value)
        {
            if (_cells != null && x < _cells.GetLength(0) && y < _cells.GetLength(1))
                _cells[x, y].Refresh(value);
        }

        private void OnDestroy() => Clear();
    }
}
