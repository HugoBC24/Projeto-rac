using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ProjectRac.Player;
using ProjectRac.Save;
using ProjectRac.Weapons;

namespace ProjectRac.UI
{
    /// <summary>
    /// Displays the "VOCÊ MORREU" overlay when PlayerHealth dies, allowing the player
    /// to Continue from the last saved checkpoint or Return to Menu.
    /// </summary>
    public class DeathScreenUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private string gameplaySceneName = "Game";
        [SerializeField] private string menuSceneName = "Menu";

        public static bool IsOpen { get; private set; }

        private PlayerHealth _playerHealth;

        private void Awake()
        {
            IsOpen = false;
            if (panelRoot == null) panelRoot = gameObject;
            panelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            BindPlayerHealth();
        }

        private void Start()
        {
            BindPlayerHealth();
        }

        private void OnDisable()
        {
            if (_playerHealth != null) _playerHealth.OnPlayerDied -= HandlePlayerDied;
            if (IsOpen) { IsOpen = false; Time.timeScale = 1f; }
        }

        public void Configure(GameObject root, Button contBtn, Button backMenuBtn)
        {
            panelRoot = root;
            continueButton = contBtn;
            menuButton = backMenuBtn;
        }

        private void BindPlayerHealth()
        {
            if (_playerHealth == null) _playerHealth = FindAnyObjectByType<PlayerHealth>(FindObjectsInactive.Include);
            if (_playerHealth != null)
            {
                _playerHealth.OnPlayerDied -= HandlePlayerDied;
                _playerHealth.OnPlayerDied += HandlePlayerDied;
            }
        }

        private void HandlePlayerDied()
        {
            if (IsOpen) return;
            IsOpen = true;

            // Close pause menu if somehow open
            var pause = FindAnyObjectByType<PauseMenuUI>(FindObjectsInactive.Include);
            if (pause != null && PauseMenuUI.IsPaused) pause.ForceCloseWithoutResume();

            DisablePlayerControls();
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (panelRoot != null) panelRoot.SetActive(true);
        }

        public void ContinueFromLastSave()
        {
            IsOpen = false;
            Time.timeScale = 1f;
            if (GameSaveManager.HasSaveFile())
            {
                GameSaveManager.LoadOnNextGameScene = true;
            }
            else
            {
                GameSaveManager.LoadOnNextGameScene = false;
                GameSaveManager.ResetSessionTracking();
            }
            SceneManager.LoadScene(gameplaySceneName);
        }

        public void ReturnToMenu()
        {
            IsOpen = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(menuSceneName);
        }

        private static void DisablePlayerControls()
        {
            var input = FindAnyObjectByType<PlayerInputHandler>();
            if (input != null) { input.ClearBufferedInputs(); input.enabled = false; }
            var fps = FindAnyObjectByType<FirstPersonController>();
            if (fps != null) fps.enabled = false;
            var look = FindAnyObjectByType<FirstPersonCameraLook>();
            if (look != null) { look.enabled = false; look.UnlockCursor(); }
            var wep = FindAnyObjectByType<PlayerWeaponInventory>();
            if (wep != null)
            {
                if (wep.CurrentWeapon is MonoBehaviour wb) wb.enabled = false;
                wep.enabled = false;
            }
        }
    }
}
