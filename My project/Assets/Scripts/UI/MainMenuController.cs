using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ProjectRac.Save;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ProjectRac.UI
{
    public class MainMenuController : MonoBehaviour
    {
        [Header("Scene Flow")]
        [SerializeField] private string startCutsceneSceneName = "StartCutscene";
        [SerializeField] private string gameplaySceneName = "Game";
        [SerializeField] private string settingsSceneName = "Settings";

        [Header("UI Buttons")]
        [SerializeField] private Button continueButton;

        private void Awake()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Start()
        {
            if (continueButton != null)
            {
                bool hasSave = GameSaveManager.HasSaveFile();
                continueButton.interactable = hasSave;
            }
        }

        public void SetContinueButton(Button button)
        {
            continueButton = button;
        }

        public void ContinueGame()
        {
            if (!GameSaveManager.HasSaveFile()) return;
            Time.timeScale = 1f;
            GameSaveManager.LoadOnNextGameScene = true;
            SceneManager.LoadScene(gameplaySceneName);
        }

        public void NewGame()
        {
            Time.timeScale = 1f;
            GameSaveManager.LoadOnNextGameScene = false;
            GameSaveManager.ResetSessionTracking();
            SceneManager.LoadScene(startCutsceneSceneName);
        }

        public void PlayGame() => NewGame();

        public void OpenSettings()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(settingsSceneName);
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
