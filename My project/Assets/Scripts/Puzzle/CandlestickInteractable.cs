using UnityEngine;
using ProjectRac.Interaction;
using ProjectRac.UI;

namespace ProjectRac.Puzzle
{
    /// <summary>
    /// Wall candlestick (sconce) interactable. Decorative sconces report that they are
    /// firmly fixed to the wall; mechanism sconces pull down like levers for the sequence puzzle.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CandlestickInteractable : MonoBehaviour, IInteractable
    {
        [Header("Puzzle Role")]
        [SerializeField] private bool isMechanism = false;
        [SerializeField] private bool isDecoyMechanism = false;
        [SerializeField] private int sequenceOrder = 0;
        [SerializeField] private string locationLabel = "";
        [SerializeField] private CandlestickPuzzleManager puzzleManager;

        [Header("Lever Animation")]
        [SerializeField] private Transform leverPivot;
        [SerializeField] private float pullAngle = 38f;
        [SerializeField] private float pullSpeed = 7f;
        [SerializeField] private float stuckShakeDuration = 0.16f;
        [SerializeField] private float stuckShakeAngle = 4.5f;

        [Header("Prompts & Feedback")]
        [SerializeField] private string pullPrompt = "[E] Interagir";
        [SerializeField] private string fixedWallMessage = "";


        [Header("Audio (Optional)")]
        [SerializeField] private AudioClip pullSound;
        [SerializeField] private AudioClip stuckSound;

        public bool IsMechanism => isMechanism;
        public bool IsDecoyMechanism => isDecoyMechanism;
        public int SequenceOrder => sequenceOrder;
        public string LocationLabel => locationLabel;
        public bool IsPulled { get; private set; }
        public bool IsLockedSolved { get; private set; }

        private Quaternion _restRotation;
        private Quaternion _targetRotation;
        private bool _isAnimating;
        private float _stuckShakeTimer;
        private AudioSource _audioSource;

        private void Awake()
        {
            if (leverPivot == null) leverPivot = transform;
            _restRotation = leverPivot.localRotation;
            _targetRotation = _restRotation;

            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.spatialBlend = 1f;
                _audioSource.playOnAwake = false;
            }
        }

        private void Update()
        {
            if (leverPivot == null) return;

            if (_stuckShakeTimer > 0f)
            {
                _stuckShakeTimer -= Time.deltaTime;
                float t = Mathf.Clamp01(_stuckShakeTimer / Mathf.Max(0.01f, stuckShakeDuration));
                float wobble = Mathf.Sin(t * Mathf.PI * 3f) * stuckShakeAngle * t;
                leverPivot.localRotation = _restRotation * Quaternion.Euler(wobble, 0f, 0f);

                if (_stuckShakeTimer <= 0f)
                {
                    leverPivot.localRotation = _restRotation;
                }
                return;
            }

            if (!_isAnimating) return;

            leverPivot.localRotation = Quaternion.Slerp(
                leverPivot.localRotation,
                _targetRotation,
                1f - Mathf.Exp(-pullSpeed * Time.deltaTime));

            if (Quaternion.Angle(leverPivot.localRotation, _targetRotation) <= 0.15f)
            {
                leverPivot.localRotation = _targetRotation;
                _isAnimating = false;
            }
        }

        public void Configure(
            bool mechanism,
            int order,
            string label,
            Transform pivot,
            CandlestickPuzzleManager manager)
        {
            isMechanism = mechanism;
            sequenceOrder = order;
            locationLabel = label ?? "";
            leverPivot = pivot != null ? pivot : transform;
            puzzleManager = manager;
            _restRotation = leverPivot.localRotation;
            _targetRotation = _restRotation;
        }

        public string GetInteractionPrompt()
        {
            if (isMechanism || isDecoyMechanism)
            {
                if (IsLockedSolved || IsPulled) return "";
                if (puzzleManager != null && (puzzleManager.IsSolved || puzzleManager.IsResetting)) return "";
            }

            return pullPrompt;
        }

        public void Interact()
        {
            if (!isMechanism && !isDecoyMechanism)
            {
                TriggerFixedFeedback();
                return;
            }

            if (IsLockedSolved || IsPulled) return;
            if (puzzleManager != null && (puzzleManager.IsSolved || puzzleManager.IsResetting)) return;

            PullLever();

            if (puzzleManager != null)
            {
                puzzleManager.OnCandlestickPulled(this);
            }
        }

        public void PullLever()
        {
            IsPulled = true;
            _targetRotation = _restRotation * Quaternion.Euler(pullAngle, 0f, 0f);
            _isAnimating = true;
            PlayClip(pullSound);
        }

        public void ResetLever()
        {
            IsPulled = false;
            _targetRotation = _restRotation;
            _isAnimating = true;
        }

        public void SetLockedSolvedImmediate()
        {
            IsPulled = true;
            IsLockedSolved = true;
            _targetRotation = _restRotation * Quaternion.Euler(pullAngle, 0f, 0f);
            _isAnimating = false;
            if (leverPivot != null) leverPivot.localRotation = _targetRotation;
        }

        private void TriggerFixedFeedback()
        {
            _stuckShakeTimer = stuckShakeDuration;
            PlayClip(stuckSound);
            FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage(fixedWallMessage, 2.4f);
        }

        private void PlayClip(AudioClip clip)
        {
            if (clip != null && _audioSource != null)
            {
                _audioSource.PlayOneShot(clip, 0.85f);
            }
        }
    }
}
