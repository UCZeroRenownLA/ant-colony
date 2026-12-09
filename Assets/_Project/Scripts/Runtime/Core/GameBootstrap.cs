using UnityEngine;

namespace AntColony.Core
{
    /// <summary>
    /// Lets the game run from any scene, including Unity's default sample scene: if the loaded scene has no
    /// <see cref="ColonyGame"/>, one is created. Remove this once the project has its own menu and scenes.
    /// </summary>
    static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnsureGame()
        {
            if (Object.FindAnyObjectByType<ColonyGame>() != null) return;
            new GameObject("Backyard Colony").AddComponent<ColonyGame>();
        }
    }
}
