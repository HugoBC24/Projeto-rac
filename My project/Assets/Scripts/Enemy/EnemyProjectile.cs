using UnityEngine;
using ProjectRac.Combat;
using ProjectRac.Player;

namespace ProjectRac.Enemy
{
    /// <summary>
    /// Deterministic, constant-speed enemy projectile. Uses kinematic step movement + swept Raycast
    /// so sibling projectiles (e.g., dual Boss knives) never collide with each other or suffer
    /// PhysX drag/impulse spikes when the player moves or stands still.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class EnemyProjectile : MonoBehaviour
    {
        [Header("Lifetime & Collision")]
        [SerializeField] private float maxLifetime = 4.0f;
        [SerializeField] private float hitSweepRadius = 0.14f;
        [SerializeField] private LayerMask hitMask = ~0;

        private Rigidbody _rigidbody;
        private Collider _collider;
        private TrailRenderer _trailRenderer;
        private EnemyProjectilePool _pool;
        private Transform _owner;
        private float _damage = 15f;
        private float _spawnTime;
        private bool _isFlying;
        private Vector3 _launchVelocity;
        private Vector3 _launchDirection;

        public Vector3 CurrentVelocity => _launchVelocity;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _collider = GetComponent<Collider>();
            _trailRenderer = GetComponent<TrailRenderer>();

            // Kinematic trigger prevents PhysX knife-on-knife impulses or random speed changes.
            _rigidbody.isKinematic = true;
            _rigidbody.useGravity = false;
            _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            if (_collider != null) _collider.isTrigger = true;
        }

        private void Update()
        {
            if (!_isFlying) return;

            if (Time.time >= _spawnTime + maxLifetime)
            {
                Recycle();
                return;
            }

            Vector3 prevPos = transform.position;
            Vector3 step = _launchVelocity * Time.deltaTime;
            float dist = step.magnitude;

            if (dist > 0.0001f)
            {
                if (Physics.SphereCast(prevPos, hitSweepRadius, _launchDirection, out RaycastHit hit, dist, hitMask, QueryTriggerInteraction.Ignore))
                {
                    if (!ShouldIgnoreCollider(hit.collider))
                    {
                        HandleImpact(hit.collider, hit.point);
                        return;
                    }
                }
                transform.position = prevPos + step;
            }
        }

        public void Launch(
            Vector3 origin,
            Vector3 direction,
            float damage,
            float speed,
            EnemyProjectilePool pool,
            Transform owner = null)
        {
            if (_collider == null) _collider = GetComponent<Collider>();
            if (_rigidbody == null) _rigidbody = GetComponent<Rigidbody>();
            if (_trailRenderer == null) _trailRenderer = GetComponent<TrailRenderer>();

            _pool = pool;
            _owner = owner;
            _damage = damage;

            _rigidbody.isKinematic = true;
            _rigidbody.useGravity = false;
            if (_collider != null) _collider.isTrigger = true;

            _launchDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            _launchVelocity = _launchDirection * Mathf.Max(0.5f, speed);

            Quaternion lookRot = Quaternion.LookRotation(_launchDirection);
            transform.SetPositionAndRotation(origin, lookRot);

            gameObject.SetActive(true);
            _trailRenderer?.Clear();

            _spawnTime = Time.time;
            _isFlying = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_isFlying || other == null || other.isTrigger) return;
            if (ShouldIgnoreCollider(other)) return;
            HandleImpact(other, transform.position);
        }

        private bool ShouldIgnoreCollider(Collider col)
        {
            if (col == null) return true;
            if (col.GetComponentInParent<EnemyProjectile>() != null) return true;
            if (_owner != null && (col.transform == _owner || col.transform.IsChildOf(_owner))) return true;
            if (col.GetComponentInParent<EnemyHealth>() != null) return true;
            return false;
        }

        private void HandleImpact(Collider col, Vector3 hitPoint)
        {
            var playerHealth = col.GetComponentInParent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(_damage, hitPoint, _launchDirection);
            }

            Recycle();
        }

        public void Recycle()
        {
            if (!_isFlying) return;

            _isFlying = false;
            _launchVelocity = Vector3.zero;
            gameObject.SetActive(false);

            if (_pool != null)
            {
                _pool.ReturnToPool(this);
            }
        }
    }
}
