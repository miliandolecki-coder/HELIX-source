using UnityEngine;

namespace BioDoku
{
    /// <summary>
    /// Rend le jeu jouable dans n'importe quelle scene : au lancement,
    /// cree automatiquement le GameManager (et toute l'UI) si absent.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (Object.FindAnyObjectByType<GameManager>() != null) return;

            var go = new GameObject("HELIX");
            go.AddComponent<GameManager>();
        }
    }
}
