using BioDoku.Data;
using UnityEngine;

namespace BioDoku.Progression
{
    /// <summary>
    /// Calcule la recompense d'un niveau termine.
    /// La difficulte reelle est deduite du puzzle (cases masquees), pas du
    /// niveau : un puzzle plus vide rapporte plus de points.
    /// </summary>
    public sealed class RewardSystem
    {
        private const string ConfigPath = "Progression/RewardConfig";

        private readonly RewardConfig _config;

        public RewardSystem()
        {
            _config = Resources.Load<RewardConfig>(ConfigPath);
        }

        /// <summary>Points rapportes par la completion du niveau (1-based pour info).</summary>
        public int Calculate(PuzzleData puzzle, int level)
        {
            int hiddenCells = CountHiddenCells(puzzle);

            int baseReward = _config != null ? _config.baseReward : 10;
            float bonus = _config != null ? _config.bonusPerHiddenCell : 0.5f;
            int minReward = _config != null ? _config.minReward : 1;

            int reward = Mathf.RoundToInt(baseReward + hiddenCells * bonus);
            return Mathf.Max(minReward, reward);
        }

        /// <summary>Nombre de cases masquables (non donnees) dans le puzzle.</summary>
        public static int CountHiddenCells(PuzzleData puzzle)
        {
            if (puzzle == null || puzzle.givens == null || puzzle.size <= 0)
                return 0;

            int hidden = 0;
            int rows = Mathf.Min(puzzle.givens.Length, puzzle.size);
            for (int y = 0; y < rows; y++)
            {
                string row = puzzle.givens[y];
                if (row == null) continue;
                for (int x = 0; x < Mathf.Min(row.Length, puzzle.size); x++)
                {
                    char c = row[x];
                    if (c == '.' || c == '_' || c == '0' || c == ' ')
                        hidden++;
                }
            }
            return hidden;
        }
    }
}
