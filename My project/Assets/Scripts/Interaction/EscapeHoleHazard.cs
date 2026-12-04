using UnityEngine;
using ProjectRac.Player;

namespace ProjectRac.Interaction
{
    /// <summary>
    /// Floor collapse hole hazard activated during the final mansion escape.
    /// Walking into the hole without jumping kills the player immediately.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class EscapeHoleHazard : MonoBehaviour
    {
        [SerializeField] private float killFloorMaxPlayerYOffset = 0.42f;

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

        private void OnTriggerStay(Collider other)
        {
            if (_triggered || other == null) return;
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health == null || health.IsDead) return;

            // Allow jumping cleanly over the hole: only kill if player's feet are near/below floor level
            float playerFeetY = health.transform.position.y;
            if (playerFeetY <= transform.position.y + killFloorMaxPlayerYOffset)
            {
                _triggered = true;
                health.TakeDamage(9999f, health.transform.position, Vector3.down);
            }
        }
    }
}
