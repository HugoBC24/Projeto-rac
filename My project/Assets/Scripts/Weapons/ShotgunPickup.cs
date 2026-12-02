using System.Collections.Generic;
using UnityEngine;
using ProjectRac.Interaction;
using ProjectRac.UI;

namespace ProjectRac.Weapons
{
    [RequireComponent(typeof(Collider))]
    public class ShotgunPickup : MonoBehaviour, IInteractable
    {
        [Header("3D Model Customization (Inspector)")]
        [Tooltip("Drag & drop any custom 3D model/prefab here to replace the world pickup model!")]
        [SerializeField] private GameObject customWorldModelPrefab;
        [SerializeField] private Vector3 modelOffset = new Vector3(0f, 0.06f, 0f);
        [SerializeField] private Vector3 modelRotation = new Vector3(0f, 35f, 0f);
        [SerializeField] private Vector3 modelScale = new Vector3(1.8f, 1.8f, 1.8f);

        [Header("Ammo & Audio")]
        [SerializeField] private int totalAmmo = 30;
        [SerializeField] private AudioClip pickupSound;

        [Header("Visual Novel Dialogue (Optional)")]
        [SerializeField] private VisualNovelDialogueUI visualNovelUI;
        [SerializeField] private List<VisualNovelDialogueLine> pickupDialogues = new List<VisualNovelDialogueLine>();

        public void ConfigureAmmo(int ammo) => totalAmmo = Mathf.Max(1, ammo);

        public void ConfigureDialogue(VisualNovelDialogueUI vnUI, List<VisualNovelDialogueLine> dialogues)
        {
            visualNovelUI = vnUI;
            pickupDialogues = dialogues ?? new List<VisualNovelDialogueLine>();
        }

        private GameObject _modelInstance;
        private bool _isPickedUp;

        private void Awake()
        {
            EnsureSolidCollider();
            ResolveWorldModel();
        }

        private void EnsureSolidCollider()
        {
            var col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = false;
            }
            else
            {
                var box = gameObject.AddComponent<BoxCollider>();
                box.size = new Vector3(0.65f, 0.45f, 1.4f);
                box.center = new Vector3(0f, 0.15f, 0f);
                box.isTrigger = false;
            }
        }

        public void ResolveWorldModel()
        {
            var existingChild = transform.Find("Shotgun_WorldModel");
            if (existingChild != null)
            {
                _modelInstance = existingChild.gameObject;
                _modelInstance.transform.localPosition = modelOffset;
                _modelInstance.transform.localRotation = Quaternion.Euler(modelRotation);
                _modelInstance.transform.localScale = modelScale;
                return;
            }

            if (customWorldModelPrefab != null)
            {
                _modelInstance = Instantiate(customWorldModelPrefab, transform);
            }
            else
            {
                _modelInstance = ShotgunWeapon.CreateDefaultShotgunViewmodel(transform);
            }

            _modelInstance.name = "Shotgun_WorldModel";
            _modelInstance.transform.localPosition = modelOffset;
            _modelInstance.transform.localRotation = Quaternion.Euler(modelRotation);
            _modelInstance.transform.localScale = modelScale;
        }

        public string GetInteractionPrompt()
        {
            return "[E] Pegar Escopeta";
        }

        public void Interact()
        {
            if (_isPickedUp) return;

            var inventory = FindAnyObjectByType<PlayerWeaponInventory>();
            if (inventory != null)
            {
                _isPickedUp = true;
                inventory.UnlockShotgun(totalAmmo, autoEquip: true);
                ProjectRac.Save.GameSaveManager.RecordCollectedPickup(transform);

                if (pickupSound != null)
                {
                    AudioSource.PlayClipAtPoint(pickupSound, transform.position, 1.0f);
                }

                if (pickupDialogues != null && pickupDialogues.Count > 0)
                {
                    if (visualNovelUI == null)
                    {
                        visualNovelUI = FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
                    }
                    visualNovelUI?.StartDialogue(pickupDialogues);
                }

                Destroy(gameObject);
            }
        }
    }
}
