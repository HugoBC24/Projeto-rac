using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ProjectRac.Player;
using ProjectRac.Weapons;

namespace ProjectRac.UI
{
    /// <summary>
    /// In-game Pause Menu toggled with ESC, offering Resume and Return to Menu.
    /// Does not conflict with DeathScreenUI, NoteInspectionUI, or VisualNovelDialogueUI.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private string menuSceneName = "Menu";

        public static bool IsPaused { get; private set; }

        private PlayerInputHandler _input;
        private FirstPersonController _fps;
        private FirstPersonCameraLook _look;
        private PlayerWeaponInventory _weapons;
        private bool _hadInput, _hadFps, _hadLook, _hadWeapons;

        private void Awake()
        {
            IsPaused = false;
            if (panelRoot == null) panelRoot = gameObject;
            panelRoot.SetActive(false);
        }

        private void OnDisable()
        {
            if (IsPaused)
            {
                IsPaused = false;
                Time.timeScale = 1f;
            }
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

            if (IsPaused)
            {
                Resume();
                return;
            }

            if (DeathScreenUI.IsOpen || NoteInspectionUI.IsInspecting || VisualNovelDialogueUI.IsActive) return;
            Pause();
        }

        public void Configure(GameObject root, Button resBtn, Button backMenuBtn)
        {
            panelRoot = root;
            resumeButton = resBtn;
            menuButton = backMenuBtn;
        }

        public void Pause()
        {
            if (IsPaused || DeathScreenUI.IsOpen) return;
            IsPaused = true;

            _input = FindAnyObjectByType<PlayerInputHandler>();
            _fps = FindAnyObjectByType<FirstPersonController>();
            _look = FindAnyObjectByType<FirstPersonCameraLook>();
            _weapons = FindAnyObjectByType<PlayerWeaponInventory>();

            _hadInput = _input != null && _input.enabled;
            _hadFps = _fps != null && _fps.enabled;
            _hadLook = _look != null && _look.enabled;
            _hadWeapons = _weapons != null && _weapons.enabled;

            if (_input != null) { _input.ClearBufferedInputs(); _input.enabled = false; }
            if (_fps != null) _fps.enabled = false;
            if (_look != null) { _look.enabled = false; _look.UnlockCursor(); }
            if (_weapons != null)
            {
                if (_weapons.CurrentWeapon is MonoBehaviour wb) wb.enabled = false;
                _weapons.enabled = false;
            }

            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (panelRoot != null) panelRoot.SetActive(true);
        }

        public void Resume()
        {
            if (!IsPaused) return;
            IsPaused = false;

            if (panelRoot != null) panelRoot.SetActive(false);
            Time.timeScale = 1f;

            if (_hadInput && _input != null) { _input.ClearBufferedInputs(); _input.enabled = true; }
            if (_hadFps && _fps != null) _fps.enabled = true;
            if (_hadLook && _look != null) { _look.enabled = true; _look.LockCursor(); }
            if (_hadWeapons && _weapons != null)
            {
                _weapons.enabled = true;
                if (_weapons.CurrentWeapon is MonoBehaviour wb) wb.enabled = true;
            }
        }

        public void ForceCloseWithoutResume()
        {
            IsPaused = false;
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public void ReturnToMenu()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(menuSceneName);
        }
    }
}
