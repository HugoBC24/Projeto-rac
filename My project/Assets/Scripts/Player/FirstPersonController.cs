using UnityEngine;

namespace ProjectRac.Player
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputHandler))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Movement Speeds")]
        [SerializeField] private float walkSpeed = 5.0f;
        [SerializeField] private float sprintSpeed = 9.0f;
        [SerializeField] private float acceleration = 12.0f;

        [Header("Jumping & Gravity")]
        [SerializeField] private float jumpHeight = 0.85f;
        [SerializeField] private float gravity = -20;
        [SerializeField] private float jumpLockoutDuration = 0.15f;

        [Header("Ground Check")]
        [SerializeField] private float groundedOffset = -0.05f;
        [SerializeField] private float groundedRadius = 0.24f;
        [SerializeField] private LayerMask groundLayers = ~0;

        [Header("Footstep Audio")]
        [SerializeField] private AudioClip[] footstepClips;
        [SerializeField] private float walkStepInterval = 0.48f;
        [SerializeField] private float sprintStepInterval = 0.29f;
        [Range(0f, 1f)] [SerializeField] private float walkStepVolume = 0.45f;
        [Range(0f, 1f)] [SerializeField] private float sprintStepVolume = 0.72f;

        public bool IsGrounded => _isGrounded;
        public float JumpHeight => jumpHeight;
        public AudioClip[] FootstepClips => footstepClips;

        private CharacterController _characterController;
        private PlayerInputHandler _inputHandler;
        private PlayerStamina _stamina;
        private AudioSource _footstepSource;
        private readonly Collider[] _groundHits = new Collider[8];
        private Vector3 _velocity;
        private float _currentSpeed;
        private float _stepTimer;
        private float _lastJumpTime = -999f;
        private bool _isGrounded;
        private bool _isSprintingNow;

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _inputHandler = GetComponent<PlayerInputHandler>();
            _stamina = GetComponent<PlayerStamina>();
            _footstepSource = GetComponent<AudioSource>();
            if (_footstepSource == null)
            {
                _footstepSource = gameObject.AddComponent<AudioSource>();
                _footstepSource.spatialBlend = 0f;
                _footstepSource.playOnAwake = false;
            }
        }

        private void Update()
        {
            CheckGrounded();
            HandleMovement();
            HandleJumpAndGravity();
            HandleFootsteps();
        }

        public void SetJumpHeight(float newJumpHeight)
        {
            jumpHeight = Mathf.Max(0.2f, newJumpHeight);
        }

        private void CheckGrounded()
        {
            // Never report grounded immediately after takeoff or while moving upward.
            if (Time.time < _lastJumpTime + jumpLockoutDuration || _velocity.y > 0.1f)
            {
                _isGrounded = false;
                return;
            }

            if (_characterController.isGrounded)
            {
                _isGrounded = true;
            }
            else
            {
                // Use OverlapSphereNonAlloc ignoring the player's own CharacterController collider so
                // ground check never self-collides and allows infinite mid-air jumps.
                Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y + groundedOffset, transform.position.z);
                int hitCount = Physics.OverlapSphereNonAlloc(spherePosition, groundedRadius, _groundHits, groundLayers, QueryTriggerInteraction.Ignore);
                bool hitExternalGround = false;
                for (int i = 0; i < hitCount; i++)
                {
                    Collider col = _groundHits[i];
                    if (col == null || col == _characterController) continue;
                    if (col.transform == transform || col.transform.IsChildOf(transform)) continue;
                    hitExternalGround = true;
                    break;
                }
                _isGrounded = hitExternalGround;
            }

            if (_isGrounded && _velocity.y < 0f)
            {
                // Small downward force to stay glued to slopes and stairs.
                _velocity.y = -2f;
            }
        }

        private void HandleMovement()
        {
            Vector2 input = _inputHandler.MoveInput;
            bool wantsToSprint = _inputHandler.IsSprinting && input != Vector2.zero;
            bool isActuallySprinting = false;

            if (wantsToSprint)
            {
                isActuallySprinting = _stamina != null ? _stamina.TryConsumeSprint(Time.deltaTime) : true;
            }

            _isSprintingNow = isActuallySprinting;
            float targetSpeed = input == Vector2.zero ? 0f : (isActuallySprinting ? sprintSpeed : walkSpeed);
            _currentSpeed = Mathf.Lerp(_currentSpeed, targetSpeed, Time.deltaTime * acceleration);

            Vector3 moveDirection = transform.right * input.x + transform.forward * input.y;
            _characterController.Move(moveDirection * (_currentSpeed * Time.deltaTime));
        }

        private void HandleFootsteps()
        {
            if (footstepClips == null || footstepClips.Length == 0 || _footstepSource == null) return;
            if (!_isGrounded || _currentSpeed < 0.8f || _inputHandler.MoveInput == Vector2.zero)
            {
                _stepTimer = 0f;
                return;
            }

            float interval = _isSprintingNow ? sprintStepInterval : walkStepInterval;
            _stepTimer += Time.deltaTime;
            if (_stepTimer >= interval)
            {
                _stepTimer = 0f;
                AudioClip clip = footstepClips[Random.Range(0, footstepClips.Length)];
                if (clip != null)
                {
                    _footstepSource.pitch = _isSprintingNow ? Random.Range(1.06f, 1.18f) : Random.Range(0.92f, 1.04f);
                    _footstepSource.PlayOneShot(clip, _isSprintingNow ? sprintStepVolume : walkStepVolume);
                }
            }
        }

        private void HandleJumpAndGravity()
        {
            if (_isGrounded && _inputHandler.JumpTriggered)
            {
                bool canJump = _stamina == null || _stamina.TryConsumeJump();
                if (canJump)
                {
                    _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                    _lastJumpTime = Time.time;
                    _isGrounded = false;
                }
            }

            _velocity.y += gravity * Time.deltaTime;
            _characterController.Move(_velocity * Time.deltaTime);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = _isGrounded ? Color.green : Color.red;
            Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y + groundedOffset, transform.position.z);
            Gizmos.DrawWireSphere(spherePosition, groundedRadius);
        }
    }
}
