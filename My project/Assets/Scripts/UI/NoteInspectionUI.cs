using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using ProjectRac.Interaction;
using ProjectRac.Player;
using ProjectRac.Weapons;

namespace ProjectRac.UI
{
    public class NoteInspectionUI : MonoBehaviour
    {
        [Header("UI Component References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text hintText;

        public static bool IsInspecting { get; private set; }
        public static int LastClosedFrame { get; private set; } = -1;
        public static event Action<InspectableNote> OnNoteClosed;

        private FirstPersonController _fpsController;
        private FirstPersonCameraLook _cameraLook;
        private PlayerInputHandler _inputHandler;
        private PlayerWeaponInventory _weaponInventory;
        private MonoBehaviour _pausedWeaponBehaviour;
        private CrosshairHUD _crosshairHUD;
        private AudioSource _audioSource;
        private InspectableNote _currentNote;
        private int _openedFrame = -1;

        private void Awake()
        {
            IsInspecting = false;
            LastClosedFrame = -1;
            if (panelRoot == null) panelRoot = gameObject;

            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.spatialBlend = 0f;
                _audioSource.playOnAwake = false;
            }

            ResolveTextReferences();
            SetPanelVisible(false);
        }

        private void OnDisable()
        {
            StopNoteAudio();
            if (IsInspecting)
            {
                RestorePlayerControl();
                IsInspecting = false;
            }
        }

        private void Update()
        {
            if (!IsInspecting) return;

            // Ignore the same frame that opened the note so pressing E does not open and immediately close it.
            if (Time.frameCount <= _openedFrame) return;

            var kb = Keyboard.current;
            if (kb != null && (kb[Key.E].wasPressedThisFrame || kb[Key.Escape].wasPressedThisFrame))
            {
                CloseNote();
            }
        }

        public void BindComponents(GameObject root, TMP_Text title, TMP_Text body, TMP_Text hint)
        {
            panelRoot = root;
            titleText = title;
            bodyText = body;
            hintText = hint;
            SetPanelVisible(false);
        }

        public void OpenNote(string title, string body, AudioClip clip = null, InspectableNote sourceNote = null)
        {
            // Prevent same-frame reopen when NoteInspectionUI.Update() closes a note before PlayerInteraction.Update() runs.
            if (Time.frameCount <= LastClosedFrame) return;

            ResolveTextReferences();
            ResolvePlayerReferences();

            if (titleText != null) titleText.text = string.IsNullOrEmpty(title) ? "" : title.ToUpper();
            if (bodyText != null) bodyText.text = body ?? "";
            if (hintText != null) hintText.text = "[E] ou [ESC] Fechar Nota";

            _currentNote = sourceNote;
            IsInspecting = true;
            _openedFrame = Time.frameCount;

            PausePlayerControl();
            SetPanelVisible(true);

            StopNoteAudio();
            if (clip != null && _audioSource != null)
            {
                _audioSource.clip = clip;
                _audioSource.volume = 0.85f;
                _audioSource.Play();
            }
        }

        public void CloseNote()
        {
            if (!IsInspecting) return;

            StopNoteAudio();
            InspectableNote closedNote = _currentNote;
            _currentNote = null;
            IsInspecting = false;
            LastClosedFrame = Time.frameCount;
            _inputHandler?.ClearBufferedInputs();
            SetPanelVisible(false);
            RestorePlayerControl();
            OnNoteClosed?.Invoke(closedNote);
        }

        private void StopNoteAudio()
        {
            if (_audioSource != null)
            {
                _audioSource.Stop();
                _audioSource.clip = null;
            }
        }

        private void PausePlayerControl()
        {
            if (_fpsController != null) _fpsController.enabled = false;
            if (_cameraLook != null) _cameraLook.enabled = false;

            if (_weaponInventory != null)
            {
                _pausedWeaponBehaviour = _weaponInventory.CurrentWeapon as MonoBehaviour;
                if (_pausedWeaponBehaviour != null) _pausedWeaponBehaviour.enabled = false;
                _weaponInventory.enabled = false;
            }

            _crosshairHUD?.SetTargetingInteractable(false, "");
        }

        private void RestorePlayerControl()
        {
            if (_fpsController != null) _fpsController.enabled = true;
            if (_cameraLook != null)
            {
                _cameraLook.enabled = true;
                _cameraLook.LockCursor();
            }

            if (_weaponInventory != null) _weaponInventory.enabled = true;
            if (_pausedWeaponBehaviour != null)
            {
                _pausedWeaponBehaviour.enabled = true;
                _pausedWeaponBehaviour = null;
            }
        }

        private void SetPanelVisible(bool visible)
        {
            if (panelRoot != null && panelRoot != gameObject)
            {
                panelRoot.SetActive(visible);
                return;
            }

            // Keep this MonoBehaviour active so Update() can still listen for E/Esc while toggling child visuals.
            for (int i = 0; i < transform.childCount; i++)
            {
                transform.GetChild(i).gameObject.SetActive(visible);
            }
        }

        private void ResolveTextReferences()
        {
            if (titleText == null) titleText = transform.Find("Backdrop/PaperCard/TitleText")?.GetComponent<TMP_Text>();
            if (bodyText == null) bodyText = transform.Find("Backdrop/PaperCard/BodyText")?.GetComponent<TMP_Text>();
            if (hintText == null) hintText = transform.Find("Backdrop/PaperCard/HintText")?.GetComponent<TMP_Text>();
        }

        private void ResolvePlayerReferences()
        {
            if (_fpsController == null) _fpsController = FindAnyObjectByType<FirstPersonController>();
            if (_cameraLook == null) _cameraLook = FindAnyObjectByType<FirstPersonCameraLook>();
            if (_inputHandler == null) _inputHandler = FindAnyObjectByType<PlayerInputHandler>();
            if (_weaponInventory == null) _weaponInventory = FindAnyObjectByType<PlayerWeaponInventory>();
            if (_crosshairHUD == null) _crosshairHUD = FindAnyObjectByType<CrosshairHUD>();
        }
    }
}
