using UnityEngine;
using ProjectRac.Interaction;

namespace ProjectRac.Puzzle
{
    [RequireComponent(typeof(Collider))]
    public class OrderPuzzleSlot : MonoBehaviour, IInteractable
    {
        [Header("Slot Configuration")]
        [SerializeField] private int slotIndex = 0;
        [SerializeField] private string slotLabel = "Pedestal 1";
        [SerializeField] private Transform itemAnchor;
        [SerializeField] private OrderPuzzleManager manager;

        public int SlotIndex => slotIndex;
        public string SlotLabel => slotLabel;
        public OrderPuzzleItem CurrentItem { get; private set; }

        public void Configure(OrderPuzzleManager puzzleManager, int index, string label, Transform anchor)
        {
            manager = puzzleManager;
            slotIndex = index;
            slotLabel = label;
            itemAnchor = anchor;
        }

        public void SetItem(OrderPuzzleItem item)
        {
            CurrentItem = item;
            if (item == null) return;

            Transform anchor = itemAnchor != null ? itemAnchor : transform;
            item.gameObject.SetActive(true);
            item.transform.SetParent(anchor, false);
            item.transform.localPosition = Vector3.zero;
            item.transform.localRotation = Quaternion.identity;
        }

        public string GetInteractionPrompt()
        {
            if (manager == null || manager.IsSolved) return "";

            OrderPuzzleItem held = manager.HeldItem;
            if (held == null)
            {
                return CurrentItem != null ? $"[E] Pegar {CurrentItem.DisplayName} ({slotLabel})" : "";
            }

            if (CurrentItem == null)
            {
                return $"[E] Colocar {held.DisplayName} em {slotLabel}";
            }

            return $"[E] Trocar {held.DisplayName} por {CurrentItem.DisplayName}";
        }

        public void Interact()
        {
            if (manager == null || manager.IsSolved) return;
            manager.InteractWithSlot(this);
        }
    }
}
