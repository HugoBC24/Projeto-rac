using UnityEngine;
using ProjectRac.Interaction;
using ProjectRac.Player;
using ProjectRac.Save;
using ProjectRac.UI;

namespace ProjectRac.Inventory
{
    /// <summary>
    /// Collectible healing item (e.g., medicinal vial / bandage) placed inside drawers.
    /// Restores player health, triggers the green heal vignette via PlayerHealth.Heal(),
    /// and persists collection in GameSaveManager.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class HealthItemPickup : MonoBehaviour, IInteractable
    {
        [Header("Healing Settings")]
        [SerializeField] private float healAmount = 45f;
        [SerializeField] private string promptText = "[E] Usar Cura";
        [SerializeField] private string healedMessage = "Vida restaurada!";
        [SerializeField] private string fullHealthMessage = "Sua vida já está cheia.";
        [SerializeField] private AudioClip healSound;

        public float HealAmount => healAmount;

        public void Configure(float amount, AudioClip clip = null)
        {
            healAmount = amount;
            if (clip != null) healSound = clip;
        }

        public string GetInteractionPrompt() => promptText;

        public void Interact()
        {
            var health = FindAnyObjectByType<PlayerHealth>();
            if (health == null || health.IsDead) return;

            var hud = FindAnyObjectByType<CrosshairHUD>();
            if (health.CurrentHealth >= health.MaxHealth - 0.5f)
            {
                hud?.ShowTemporaryMessage(fullHealthMessage, 2.2f);
                return;
            }

            health.Heal(healAmount);

            if (healSound != null)
            {
                AudioSource.PlayClipAtPoint(healSound, transform.position, 0.85f);
            }

            hud?.ShowTemporaryMessage(healedMessage, 2.5f);

            var drawer = GetComponentInParent<DrawerController>();
            if (drawer != null) drawer.ClearContainedInteractable();

            GameSaveManager.RecordCollectedPickup(transform);
            gameObject.SetActive(false);
        }
    }
}
