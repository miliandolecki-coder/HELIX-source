using System;
using BioDoku.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BioDoku.View
{
    /// <summary>
    /// Composant vue d'une cellule : affiche la valeur et relaie le clic.
    /// Ne contient aucune regle metier — toute la logique est dans GridModel.
    /// </summary>
    public class Cell : MonoBehaviour
    {
        private static readonly Color GivenColor = new Color(0.14f, 0.22f, 0.38f);   // bleu nuit (donnee)
        private static readonly Color EditableColor = new Color(0.07f, 0.12f, 0.22f); // fond sombre (a remplir)

        private Image _background;
        private Text _label;
        private Button _button;
        private CellState _state = CellState.Empty;
        private BioBase _value = BioBase.None;

        public int X { get; private set; }
        public int Y { get; private set; }

        /// <summary>Le joueur a clique sur la case.</summary>
        public event Action<Cell> Clicked;

        public static Cell Create(Transform parent, int x, int y, float size)
        {
            var go = new GameObject($"Cell_{x}_{y}", typeof(RectTransform),
                typeof(Image), typeof(Button), typeof(Cell));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = new Vector2(size, size);

            var cell = go.GetComponent<Cell>();
            cell.X = x;
            cell.Y = y;
            cell._background = go.GetComponent<Image>();
            cell._button = go.GetComponent<Button>();
            cell._button.onClick.AddListener(() => cell.Clicked?.Invoke(cell));

            cell._label = UiFactory.CreateText(rt, "Label", string.Empty, Mathf.RoundToInt(size * 0.55f));
            cell._label.raycastTarget = false;
            return cell;
        }

        /// <summary>Met a jour l'affichage complet (etat + valeur + erreur).</summary>
        public void SetData(CellData data)
        {
            _state = data.State;
            Refresh(data.Value);
        }

        public void Refresh(BioBase value)
        {
            _value = value;
            _label.text = value == BioBase.None ? string.Empty : value.ToSymbol().ToString();
            var theme = UiFactory.Theme;
            _label.color = _state == CellState.Given
                ? (theme != null ? theme.cellGivenText : new Color(0.2f, 0.84f, 1f))
                : (theme != null ? theme.cellInputText : new Color(0.91f, 0.96f, 1f));
            // Apparence de bases achetee en boutique (CosmeticManager).
            _label.fontStyle = BioDoku.Shop.CosmeticManager.LabelFontStyle;
            ApplyColors();
        }

        private void ApplyColors()
        {
            var theme = UiFactory.Theme;
            _background.color = _state == CellState.Given
                ? (theme != null ? theme.cellGiven : GivenColor)
                : (theme != null ? theme.cellEditable : EditableColor);
        }

        /// <summary>Reapplique les couleurs du theme courant (changement boutique).</summary>
        public void RefreshTheme() => Refresh(_value);
    }
}
