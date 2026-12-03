using System;
using UnityEngine;
using ProjectRac.Interaction;
using ProjectRac.UI;

namespace ProjectRac.Inventory
{
    [RequireComponent(typeof(Collider))]
    public class KeyItemPickup : MonoBehaviour, IInteractable
    {
        [Header("Key Settings")]
        [SerializeField] private string keyId = "key_lavanderia";
        [SerializeField] private string displayName = "Chave";
        [SerializeField] private string promptText = "[E] Pegar Chave";
        [SerializeField] private string collectedMessage = "Chave obtida";

        [Header("Visual Animation (Freestanding)")]
        [SerializeField] private bool animateWhenFreestanding = true;
        [SerializeField] private float spinSpeed = 52f;
        [SerializeField] private float bobAmplitude = 0.03f;
        [SerializeField] private float bobFrequency = 2.2f;
        [SerializeField] private Transform visualRoot;

        [Header("Audio (Optional)")]
        [SerializeField] private AudioClip pickupSound;

        public string KeyId => keyId;
        public string DisplayName => displayName;
        public bool IsCollected => _collected;
        public event Action<KeyItemPickup> OnCollected;

        private bool _collected;
        private bool _insideDrawer;
        private Vector3 _visualBaseLocalPos;

        private void Awake()
        {
            if (visualRoot == null) visualRoot = transform;
            _visualBaseLocalPos = visualRoot.localPosition;
            _insideDrawer = GetComponentInParent<DrawerController>() != null;
        }

        private void Update()
        {
            if (_collected || _insideDrawer || !animateWhenFreestanding || visualRoot == null) return;

            visualRoot.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
            if (visualRoot != transform)
            {
                float offsetY = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
                visualRoot.localPosition = _visualBaseLocalPos + new Vector3(0f, offsetY, 0f);
            }
        }

        public void Configure(
            string id,
            string label,
            Transform visual = null,
            string customPrompt = null,
            string customCollectedMessage = null,
            bool freestandingAnimation = true)
        {
            keyId = id;
            displayName = label;
            promptText = string.IsNullOrEmpty(customPrompt) ? $"[E] Pegar {label}" : customPrompt;
            collectedMessage = string.IsNullOrEmpty(customCollectedMessage) ? $"{label} obtida!" : customCollectedMessage;
            visualRoot = visual != null ? visual : transform;
            animateWhenFreestanding = freestandingAnimation;
            _visualBaseLocalPos = visualRoot.localPosition;
        }

        public string GetInteractionPrompt()
        {
            return _collected ? "" : promptText;
        }

        public void Interact()
        {
            if (_collected) return;

            var inventory = FindAnyObjectByType<PlayerKeyItemInventory>();
            if (inventory == null)
            {
                GameObject player = GameObject.FindWithTag("Player") ?? GameObject.Find("Player");
                if (player != null) inventory = player.AddComponent<PlayerKeyItemInventory>();
            }

            if (inventory == null) return;

            inventory.AddKeyItem(keyId);
            _collected = true;

            GetComponentInParent<DrawerController>()?.ClearContainedInteractable();
            ProjectRac.Save.GameSaveManager.RecordCollectedPickup(transform);

            if (pickupSound != null)
            {
                AudioSource.PlayClipAtPoint(pickupSound, transform.position, 0.9f);
            }

            var crosshair = FindAnyObjectByType<CrosshairHUD>();
            string msg = string.IsNullOrEmpty(collectedMessage) ? $"{displayName} obtida!" : collectedMessage;
            crosshair?.ShowTemporaryMessage(msg, 3.5f);

            OnCollected?.Invoke(this);
            gameObject.SetActive(false);
        }
    }
}
