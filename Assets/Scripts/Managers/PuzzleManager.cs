using System.Collections.Generic;
using System.Linq;
using BioDoku.Data;
using UnityEngine;

namespace BioDoku.Managers
{
    /// <summary>
    /// Fournit les puzzles au gameplay.
    ///
    /// Deux sources possibles :
    /// - LevelManager (procedural, illimite) si fourni au constructeur ;
    /// - sinon les PuzzleData de Resources/Puzzles (catalogue fini).
    ///
    /// Le gameplay ne voit aucune difference : Current retourne un PuzzleData.
    /// </summary>
    public class PuzzleManager
    {
        public const string ResourcesFolder = "Puzzles";

        private readonly List<PuzzleData> _puzzles = new List<PuzzleData>();
        private readonly LevelManager _levelManager;

        public PuzzleManager(LevelManager levelManager = null)
        {
            _levelManager = levelManager;

            if (_levelManager == null)
            {
                _puzzles.AddRange(Resources.LoadAll<PuzzleData>(ResourcesFolder)
                    .OrderBy(p => p.order)
                    .ThenBy(p => p.levelId)
                    .ThenBy(p => p.name));

                if (_puzzles.Count == 0)
                    Debug.LogWarning($"[PuzzleManager] Aucun PuzzleData trouve dans Resources/{ResourcesFolder}");

                // Garde-fous pour les gros catalogues : ids vides ou doublons.
                var seen = new HashSet<string>();
                foreach (var p in _puzzles)
                {
                    if (string.IsNullOrEmpty(p.levelId))
                        Debug.LogWarning($"[PuzzleManager] '{p.name}' n'a pas de levelId.");
                    else if (!seen.Add(p.levelId))
                        Debug.LogWarning($"[PuzzleManager] levelId duplique : {p.levelId} ({p.name})");
                }
            }
        }

        /// <summary>Catalogue procedural = infini.</summary>
        public IReadOnlyList<PuzzleData> All => _puzzles;

        /// <summary>int.MaxValue en mode procedural : le niveau n'a pas de fin.</summary>
        public int Count => _levelManager != null ? int.MaxValue : _puzzles.Count;

        public int CurrentIndex { get; private set; }

        public PuzzleData Current
        {
            get
            {
                if (_levelManager != null)
                    return _levelManager.GetLevel(CurrentIndex);
                return _puzzles.Count > 0
                    ? _puzzles[Mathf.Clamp(CurrentIndex, 0, _puzzles.Count - 1)]
                    : null;
            }
        }

        public bool Select(int index)
        {
            if (_levelManager != null)
            {
                if (index < 0) return false;
                CurrentIndex = index;
                return true;
            }

            if (index < 0 || index >= _puzzles.Count) return false;
            CurrentIndex = index;
            return true;
        }

        public bool MoveNext()
        {
            if (CurrentIndex + 1 >= Count) return false;
            CurrentIndex++;
            return true;
        }

        public bool HasNext => CurrentIndex + 1 < Count;
    }
}
