using UnityEngine;
using UnityEngine.InputSystem;
using ProjectRac.Inventory;
using ProjectRac.Player;
using ProjectRac.UI;

namespace ProjectRac.Interaction
{
    /// <summary>
    /// Amnesia-style heavy furniture grab/push/pull mechanic controlled by holding Right Mouse Button (RMB).
    /// While held, camera look pauses so mouse delta directly pushes/pulls the heavy Rigidbody along the floor.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class AmnesiaPushableFurniture : MonoBehaviour
    {
        [Header("Grab & Push Settings")]
        [SerializeField] private float grabDistance = 3.2f;
        [SerializeField] private float maxHoldDistance = 4.2f;
        [SerializeField] private float mousePushSensitivity = 0.24f;
        [SerializeField] private float maxSlideSpeed = 2.0f;
        [SerializeField] private string hoverPrompt = "[Botao Direito] Segurar e Empurrar Poltrona";
        [SerializeField] private string holdingPrompt = "Mova o mouse para empurrar / puxar (Solte Botao Direito)";

        [Header("Audio")]
        [SerializeField] private AudioClip scrapeSound;
        [SerializeField] private float maxScrapeVolume = 0.75f;

        public bool IsGrabbed => _isGrabbed;

        private Rigidbody _rb;
        private AudioSource _audioSource;
        private Camera _playerCamera;
        private FirstPersonCameraLook _cameraLook;
        private CrosshairHUD _crosshairHUD;
        private bool _isGrabbed;
        private bool _isHovering;
        private Vector3 _pendingMouseVelocity;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.mass = 18f;
            _rb.linearDamping = 10f;
            _rb.angularDamping = 10f;
            _rb.useGravity = false;
            _rb.isKinematic = true;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            _rb.constraints = RigidbodyConstraints.FreezePositionY
                            | RigidbodyConstraints.FreezeRotationX
                            | RigidbodyConstraints.FreezeRotationY
                            | RigidbodyConstraints.FreezeRotationZ;

            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.spatialBlend = 0.85f;
                _audioSource.loop = true;
                _audioSource.playOnAwake = false;
            }
        }

        private void Start()
        {
            IgnoreFloorItemCollisions();
        }

        public void ConfigurePrompts(string hover, string holding = null)
        {
            if (!string.IsNullOrEmpty(hover)) hoverPrompt = hover;
            if (!string.IsNullOrEmpty(holding)) holdingPrompt = holding;
        }

        public void SetScrapeSound(AudioClip clip) => scrapeSound = clip;

        private void IgnoreFloorItemCollisions()
        {
            var myCols = GetComponentsInChildren<Collider>(true);
            if (myCols == null || myCols.Length == 0) return;

            IgnoreAgainstType<InspectableNote>(myCols);
            IgnoreAgainstType<KeyItemPickup>(myCols);
            IgnoreAgainstType<ClockPiecePickup>(myCols);
        }

        private static void IgnoreAgainstType<T>(Collider[] myCols) where T : Component
        {
            var targets = FindObjectsByType<T>(FindObjectsInactive.Include);
            for (int i = 0; i < targets.Length; i++)
            {
                var cols = targets[i].GetComponentsInChildren<Collider>(true);
                for (int j = 0; j < cols.Length; j++)
                {
                    if (cols[j] == null) continue;
                    for (int k = 0; k < myCols.Length; k++)
                    {
                        if (myCols[k] != null && myCols[k] != cols[j])
                            Physics.IgnoreCollision(myCols[k], cols[j], true);
                    }
                }
            }
        }

        private void OnDisable()
        {
            if (_isGrabbed) ReleaseGrab();
        }

        private void Update()
        {
            ResolveReferences();
            if (_playerCamera == null) return;

            if (NoteInspectionUI.IsInspecting || VisualNovelDialogueUI.IsActive)
            {
                if (_isGrabbed) ReleaseGrab();
                ClearHoverPrompt();
                return;
            }

            var mouse = Mouse.current;
            if (mouse == null) return;

            if (_isGrabbed)
            {
                float dist = Vector3.Distance(_playerCamera.transform.position, transform.position);
                if (!mouse.rightButton.isPressed || dist > maxHoldDistance)
                {
                    ReleaseGrab();
                    return;
                }

                Vector2 delta = mouse.delta.ReadValue();
                Vector3 camForward = _playerCamera.transform.forward;
                camForward.y = 0f;
                camForward = camForward.sqrMagnitude > 0.001f ? camForward.normalized : Vector3.forward;

                Vector3 camRight = _playerCamera.transform.right;
                camRight.y = 0f;
                camRight = camRight.sqrMagnitude > 0.001f ? camRight.normalized : Vector3.right;

                Vector3 desired = (camRight * delta.x + camForward * delta.y) * mousePushSensitivity;
                if (desired.magnitude > maxSlideSpeed) desired = desired.normalized * maxSlideSpeed;
                _pendingMouseVelocity = desired;

                _crosshairHUD?.SetTargetingInteractable(true, holdingPrompt);
                return;
            }

            bool targeted = IsCameraTargetingThis();
            if (targeted)
            {
                _isHovering = true;
                _crosshairHUD?.SetTargetingInteractable(true, hoverPrompt);

                if (mouse.rightButton.wasPressedThisFrame)
                {
                    BeginGrab();
                }
            }
            else if (_isHovering)
            {
                ClearHoverPrompt();
            }
        }

        private void FixedUpdate()
        {
            if (_rb == null) return;

            if (_isGrabbed)
            {
                Vector3 currentHoriz = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
                Vector3 smoothed = Vector3.Lerp(currentHoriz, _pendingMouseVelocity, 1f - Mathf.Exp(-14f * Time.fixedDeltaTime));
                _rb.linearVelocity = new Vector3(smoothed.x, 0f, smoothed.z);
                _pendingMouseVelocity = Vector3.Lerp(_pendingMouseVelocity, Vector3.zero, 1f - Mathf.Exp(-12f * Time.fixedDeltaTime));
            }

            UpdateScrapeAudio();
        }

        public void SimulatePushStep(Vector3 worldVelocity)
        {
            if (_rb == null) return;
            if (_rb.isKinematic) _rb.isKinematic = false;
            _rb.linearVelocity = new Vector3(worldVelocity.x, 0f, worldVelocity.z);
        }

        private void BeginGrab()
        {
            _isGrabbed = true;
            _pendingMouseVelocity = Vector3.zero;
            if (_rb != null) _rb.isKinematic = false;
            if (_cameraLook != null) _cameraLook.enabled = false;
            _crosshairHUD?.SetTargetingInteractable(true, holdingPrompt);
        }

        private void ReleaseGrab()
        {
            _isGrabbed = false;
            _pendingMouseVelocity = Vector3.zero;
            if (_rb != null)
            {
                if (!_rb.isKinematic)
                {
                    _rb.linearVelocity = Vector3.zero;
                    _rb.angularVelocity = Vector3.zero;
                }
                _rb.isKinematic = true;
            }
            if (_cameraLook != null) _cameraLook.enabled = true;
            ClearHoverPrompt();
        }

        private bool IsCameraTargetingThis()
        {
            Ray ray = new Ray(_playerCamera.transform.position, _playerCamera.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, grabDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                return hit.collider != null && hit.collider.GetComponentInParent<AmnesiaPushableFurniture>() == this;
            }
            return false;
        }

        private void ClearHoverPrompt()
        {
            if (!_isHovering && !_isGrabbed) return;
            _isHovering = false;
            _crosshairHUD?.SetTargetingInteractable(false, "");
        }

        private void UpdateScrapeAudio()
        {
            if (_audioSource == null || scrapeSound == null) return;
            if (_rb == null || _rb.isKinematic)
            {
                if (_audioSource.isPlaying) _audioSource.Stop();
                return;
            }

            float speed = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z).magnitude;
            if (speed > 0.08f)
            {
                if (_audioSource.clip != scrapeSound) _audioSource.clip = scrapeSound;
                if (!_audioSource.isPlaying) _audioSource.Play();
                _audioSource.volume = Mathf.Clamp01(speed / Mathf.Max(0.1f, maxSlideSpeed)) * maxScrapeVolume;
            }
            else if (_audioSource.isPlaying)
            {
                _audioSource.Stop();
            }
        }

        private void ResolveReferences()
        {
            if (_playerCamera == null) _playerCamera = Camera.main;
            if (_cameraLook == null) _cameraLook = FindAnyObjectByType<FirstPersonCameraLook>();
            if (_crosshairHUD == null) _crosshairHUD = FindAnyObjectByType<CrosshairHUD>();
        }
    }
}
