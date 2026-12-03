using UnityEngine;
using ProjectRac.Player;

namespace ProjectRac.Enemy
{
    /// <summary>
    /// Lightweight luminous orb projectile flying in the XZ arena plane during the Boss top-down phase.
    /// </summary>
    public class BossOrbProjectile : MonoBehaviour
    {
        private BossOrbPool _pool;
        private Transform _playerTransform;
        private PlayerHealth _playerHealth;
        private Vector3 _velocity;
        private float _damage;
        private float _hitRadiusSqr;
        private float _minX, _maxX, _minZ, _maxZ;
        private float _spawnTime;
        private float _maxLifetime;
        private bool _active;

        public bool IsActive => _active;

        public void Launch(
            BossOrbPool pool,
            Vector3 origin,
            Vector3 directionXZ,
            float speed,
            float damage,
            float hitRadius,
            Transform playerTransform,
            PlayerHealth playerHealth,
            float minX, float maxX, float minZ, float maxZ,
            float maxLifetime = 7f)
        {
            _pool = pool;
            _playerTransform = playerTransform;
            _playerHealth = playerHealth;
            _damage = damage;
            _hitRadiusSqr = hitRadius * hitRadius;
            _minX = minX;
            _maxX = maxX;
            _minZ = minZ;
            _maxZ = maxZ;
            _maxLifetime = maxLifetime;

            Vector3 dir = directionXZ;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            dir.Normalize();

            _velocity = dir * speed;
            transform.position = origin;
            _spawnTime = Time.time;
            _active = true;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!_active) return;

            Vector3 pos = transform.position + _velocity * Time.deltaTime;
            transform.position = pos;

            if (Time.time >= _spawnTime + _maxLifetime ||
                pos.x < _minX || pos.x > _maxX || pos.z < _minZ || pos.z > _maxZ)
            {
                Recycle();
                return;
            }

            if (_playerTransform != null && _playerHealth != null && _playerHealth.CurrentHealth > 0f)
            {
                float dx = pos.x - _playerTransform.position.x;
                float dz = pos.z - _playerTransform.position.z;
                if (dx * dx + dz * dz <= _hitRadiusSqr)
                {
                    if (_pool == null || _pool.CanDamagePlayer())
                    {
                        _playerHealth.TakeDamage(_damage, pos, _velocity.normalized);
                        _pool?.NotifyPlayerDamaged();
                    }
                    Recycle();
                }
            }
        }

        public void Recycle()
        {
            if (!_active) return;
            _active = false;
            gameObject.SetActive(false);
            _pool?.ReturnOrb(this);
        }
    }
}
