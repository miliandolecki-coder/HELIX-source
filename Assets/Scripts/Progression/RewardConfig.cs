using BioDoku.Core;
using UnityEngine;

namespace BioDoku.Progression
{
    /// <summary>
    /// Configuration des rewards — ScriptableObject modifiable dans l'Inspector.
    /// Asset attendu : Resources/Progression/RewardConfig.asset
    /// (des valeurs par defaut sont utilisees si l'asset est absent).
    /// </summary>
    [CreateAssetMenu(fileName = "RewardConfig", menuName = "HELIX/Reward Config", order = 1)]
    public class RewardConfig : ScriptableObject
    {
        [Tooltip("Points gagnes pour terminer un niveau (base)")]
        public int baseReward = 10;

        [Tooltip("Points supplementaires par case masquee dans le puzzle")]
        public float bonusPerHiddenCell = 0.5f;

        [Tooltip("Recompense minimale garantie")]
        public int minReward = 1;
    }
}
