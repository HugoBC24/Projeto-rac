using UnityEngine;

namespace ProjectRac.Interaction
{
    [RequireComponent(typeof(Collider))]
    public class ChestController : MonoBehaviour, IInteractable
    {
        [Header("Lid Hinge Settings")]
        [SerializeField] private Transform lidPivot;
        [SerializeField] private float openAngleX = -105f;
        [SerializeField] private float openSpeed = 7f;
        [SerializeField] private Collider containedPickupCollider;
        [SerializeField] private Collider[] additionalContainedColliders;

        [Header("Slide-Out Under Bed (Optional)")]
        [SerializeField] private bool requireSlideOutFirst = false;
        [SerializeField] private Vector3 slideOutWorldOffset = new Vector3(0f, 0f, 1.05f);
        [SerializeField] private float slideOutDuration = 0.9f;
        [SerializeField] private string pullOutPrompt = "[E] Puxar Bau";
        [SerializeField] private AudioClip slideSound;

        [Header("Prompts & Audio")]
        [SerializeField] private string openPrompt = "[E] Abrir Bau";
        [SerializeField] private string closePrompt = "[E] Fechar Bau";
        [SerializeField] private AudioClip openSound;
        [SerializeField] private AudioClip closeSound;

        public bool IsOpen { get; private set; }
        public bool IsPulledOut => !requireSlideOutFirst || _isPulledOut;

        private Quaternion _closedRot;
        private Quaternion _openRot;
        private Quaternion _targetRot;
        private bool _isAnimating;
        private bool _isPulledOut;
        private bool _isSlidingOut;
        private float _slideElapsed;
        private Vector3 _slideStartWorldPos;
        private Vector3 _slideTargetWorldPos;
        private AudioSource _audioSource;

        private void Awake()
        {
            if (lidPivot == null) lidPivot = transform;

            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.spatialBlend = 1f;
                _audioSource.playOnAwake = false;
            }

            _closedRot = lidPivot.localRotation;
            _openRot = _closedRot * Quaternion.Euler(openAngleX, 0f, 0f);
            _targetRot = _closedRot;
            IsOpen = false;
            _isPulledOut = !requireSlideOutFirst;
            _isSlidingOut = false;
            SetContainedPickupInteractable(false);
        }

        private void Update()
        {
            if (_isSlidingOut)
            {
                float duration = Mathf.Max(0.15f, slideOutDuration);
                _slideElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_slideElapsed / duration);
                float eased = t * t * (3f - 2f * t); // smoothstep
                transform.position = Vector3.Lerp(_slideStartWorldPos, _slideTargetWorldPos, eased);

                if (t >= 1f)
                {
                    transform.position = _slideTargetWorldPos;
                    _isSlidingOut = false;
                    _isPulledOut = true;
                    StopMotionAudio();
                }
                return;
            }

            if (!_isAnimating || lidPivot == null) return;

            lidPivot.localRotation = Quaternion.Slerp(lidPivot.localRotation, _targetRot, 1f - Mathf.Exp(-openSpeed * Time.deltaTime));
            if (Quaternion.Angle(lidPivot.localRotation, _targetRot) <= 0.35f)
            {
                lidPivot.localRotation = _targetRot;
                _isAnimating = false;
                StopMotionAudio();
            }
        }

        private void OnDisable()
        {
            StopMotionAudio();
        }

        public void Configure(Transform pivot, Collider innerPickupCollider)
        {
            lidPivot = pivot;
            containedPickupCollider = innerPickupCollider;
        }

        public void SetAdditionalContainedColliders(Collider[] extras)
        {
            additionalContainedColliders = extras;
        }

        public void ConfigureSlideOut(Vector3 worldOffset, float duration = 0.9f)
        {
            requireSlideOutFirst = true;
            slideOutWorldOffset = worldOffset;
            slideOutDuration = Mathf.Max(0.15f, duration);
        }

        public string GetInteractionPrompt()
        {
            if (_isSlidingOut) return "";
            if (requireSlideOutFirst && !_isPulledOut) return pullOutPrompt;

            if (IsOpen && TryGetActiveContainedInteractable(out IInteractable contained))
            {
                string itemPrompt = contained.GetInteractionPrompt();
                if (!string.IsNullOrEmpty(itemPrompt)) return itemPrompt;
            }

            return IsOpen ? closePrompt : openPrompt;
        }

        public void Interact()
        {
            if (_isSlidingOut) return;

            if (requireSlideOutFirst && !_isPulledOut)
            {
                StartSlideOut();
                return;
            }

            if (IsOpen && TryGetActiveContainedInteractable(out IInteractable contained))
            {
                contained.Interact();
                return;
            }

            if (IsOpen) Close();
            else Open();
        }

        public void RestoreState(bool pulledOut, bool open)
        {
            _isSlidingOut = false;
            if (requireSlideOutFirst && pulledOut && !_isPulledOut)
            {
                transform.position += slideOutWorldOffset;
                _isPulledOut = true;
            }

            IsOpen = open;
            _isAnimating = false;
            _targetRot = open ? _openRot : _closedRot;
            if (lidPivot != null) lidPivot.localRotation = _targetRot;
            SetContainedPickupInteractable(open);
        }

        private bool TryGetActiveContainedInteractable(out IInteractable interactable)
        {
            interactable = null;
            if (containedPickupCollider != null && containedPickupCollider.gameObject.activeInHierarchy)
            {
                interactable = containedPickupCollider.GetComponent<IInteractable>();
                if (interactable != null) return true;
            }

            if (additionalContainedColliders != null)
            {
                for (int i = 0; i < additionalContainedColliders.Length; i++)
                {
                    var extra = additionalContainedColliders[i];
                    if (extra != null && extra.gameObject.activeInHierarchy)
                    {
                        interactable = extra.GetComponent<IInteractable>();
                        if (interactable != null) return true;
                    }
                }
            }
            return false;
        }

        private void StartSlideOut()
        {
            _isSlidingOut = true;
            _slideElapsed = 0f;
            _slideStartWorldPos = transform.position;
            _slideTargetWorldPos = _slideStartWorldPos + slideOutWorldOffset;
            PlayMotionAudio(slideSound);
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            _targetRot = _openRot;
            _isAnimating = true;
            SetContainedPickupInteractable(true);
            PlayMotionAudio(openSound);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _targetRot = _closedRot;
            _isAnimating = true;
            SetContainedPickupInteractable(false);
            PlayMotionAudio(closeSound);
        }

        private void PlayMotionAudio(AudioClip clip)
        {
            if (clip != null && _audioSource != null)
            {
                _audioSource.Stop();
                _audioSource.clip = clip;
                _audioSource.volume = 0.85f;
                _audioSource.Play();
            }
        }

        private void StopMotionAudio()
        {
            if (_audioSource != null)
            {
                _audioSource.Stop();
                _audioSource.clip = null;
            }
        }

        private void SetContainedPickupInteractable(bool enabledState)
        {
            if (containedPickupCollider != null) containedPickupCollider.enabled = enabledState;
            if (additionalContainedColliders != null)
            {
                for (int i = 0; i < additionalContainedColliders.Length; i++)
                {
                    if (additionalContainedColliders[i] != null) additionalContainedColliders[i].enabled = enabledState;
                }
            }
        }
    }
}
