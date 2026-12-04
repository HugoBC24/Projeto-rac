using UnityEngine;
using UnityEngine.AI;

namespace ProjectRac.Enemy
{
    /// <summary>
    /// Plays 3D spatialized footsteps synchronized to NavMeshAgent movement.
    /// Automatically stays silent when the enemy is dead, stopped, or waiting in Idle.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyFootstepAudio : MonoBehaviour
    {
        [Header("Footstep Audio")]
        [SerializeField] private AudioClip stepClip;
        [SerializeField] private float baseStepInterval = 0.62f;
        [SerializeField] private float minStepInterval = 0.28f;
        [SerializeField] private float referenceWalkSpeed = 2.6f;
        [Range(0f, 1f)] [SerializeField] private float stepVolume = 0.78f;
        [SerializeField] private Vector2 pitchRange = new Vector2(0.92f, 1.08f);
        [SerializeField] private float maxHearingDistance = 20f;

        public AudioClip StepClip => stepClip;

        private NavMeshAgent _agent;
        private EnemyHealth _health;
        private AudioSource _audioSource;
        private float _stepTimer;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _health = GetComponent<EnemyHealth>();

            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
            }
            _audioSource.spatialBlend = 1f;
            _audioSource.rolloffMode = AudioRolloffMode.Linear;
            _audioSource.minDistance = 2.2f;
            _audioSource.maxDistance = maxHearingDistance;
            _audioSource.playOnAwake = false;
        }

        public void Configure(AudioClip clip, float interval, float minInterval, float volume, Vector2 pitch)
        {
            stepClip = clip;
            baseStepInterval = interval;
            minStepInterval = minInterval;
            stepVolume = volume;
            pitchRange = pitch;
        }

        private void Update()
        {
            if (stepClip == null || _agent == null || _audioSource == null) return;
            if (_health != null && _health.IsDead) return;
            if (!_agent.enabled || !_agent.isOnNavMesh || _agent.isStopped)
            {
                _stepTimer = 0f;
                return;
            }

            float speed = _agent.velocity.magnitude;
            if (speed < 0.30f)
            {
                _stepTimer = 0f;
                return;
            }

            float speedRatio = Mathf.Max(0.5f, speed / Mathf.Max(0.5f, referenceWalkSpeed));
            float interval = Mathf.Clamp(baseStepInterval / speedRatio, minStepInterval, baseStepInterval * 1.4f);

            _stepTimer += Time.deltaTime;
            if (_stepTimer >= interval)
            {
                _stepTimer = 0f;
                _audioSource.pitch = Random.Range(pitchRange.x, pitchRange.y);
                _audioSource.PlayOneShot(stepClip, stepVolume);
            }
        }
    }
}
