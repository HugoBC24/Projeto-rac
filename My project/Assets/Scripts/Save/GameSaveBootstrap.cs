using System.Collections;
using UnityEngine;

namespace ProjectRac.Save
{
    public class GameSaveBootstrap : MonoBehaviour
    {
        private IEnumerator Start()
        {
            if (!GameSaveManager.LoadOnNextGameScene) yield break;

            GameSaveManager.LoadOnNextGameScene = false;
            // Wait one frame so all Awake/Start methods (player, weapons, intro dialogue, puzzles) finish initializing
            yield return null;
            GameSaveManager.TryLoadIntoCurrentScene();
        }
    }
}
