using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ProjectRac.UI
{
    public class MainMenuController : MonoBehaviour
    {
        [Header("Scene Flow")]
        [SerializeField] private string startCutsceneSceneName = "StartCutscene";

        private void Awake()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void PlayGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(startCutsceneSceneName);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
