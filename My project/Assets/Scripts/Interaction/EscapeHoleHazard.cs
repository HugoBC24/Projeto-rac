using UnityEngine;
using ProjectRac.Player;

namespace ProjectRac.Interaction
{
    /// <summary>
    /// Lethal void trigger placed below a real physical floor hole opened during the final escape.
    /// When the player falls through the open hole into the blue skybox void, kills them immediately.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class EscapeHoleHazard : MonoBehaviour
    {
        private bool _triggered;

        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void OnEnable()
        {
            _triggered = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            TryKill(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryKill(other);
        }

        private void TryKill(Collider other)
        {
            if (_triggered || other == null) return;
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health == null || health.IsDead) return;

            _triggered = true;
            health.TakeDamage(9999f, health.transform.position, Vector3.down);
        }
    }
}
