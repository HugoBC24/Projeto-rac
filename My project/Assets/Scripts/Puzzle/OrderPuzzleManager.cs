using UnityEngine;
using ProjectRac.Inventory;
using ProjectRac.UI;

namespace ProjectRac.Puzzle
{
    public class OrderPuzzleManager : MonoBehaviour
    {
        [Header("Puzzle Slots (Order: 0 -> 1 -> 2)")]
        [SerializeField] private OrderPuzzleSlot[] slots = new OrderPuzzleSlot[3];

        [Header("Puzzle Items (Initial Scrambled Order)")]
        [SerializeField] private OrderPuzzleItem[] initialSlotItems = new OrderPuzzleItem[3];

        [Header("Reward")]
        [SerializeField] private GameObject rewardSealCover;
        [SerializeField] private ClockPiecePickup rewardClockPiece;
        [SerializeField] private string solvedMessage = "Enigma do Quarto da Filha resolvido! Uma peca do relogio foi liberada.";

        [Header("Audio (Optional)")]
        [SerializeField] private AudioClip placeSound;
        [SerializeField] private AudioClip solvedSound;

        public bool IsSolved { get; private set; }
        public OrderPuzzleItem HeldItem { get; private set; }

        private AudioSource _audioSource;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.spatialBlend = 1f;
                _audioSource.playOnAwake = false;
            }
        }

        private void Start()
        {
            if (IsSolved) return;

            if (rewardClockPiece != null) rewardClockPiece.gameObject.SetActive(false);
            if (rewardSealCover != null) rewardSealCover.SetActive(true);

            for (int i = 0; i < slots.Length && i < initialSlotItems.Length; i++)
            {
                if (slots[i] != null && initialSlotItems[i] != null)
                {
                    slots[i].SetItem(initialSlotItems[i]);
                }
            }
        }

        public void Configure(
            OrderPuzzleSlot[] puzzleSlots,
            OrderPuzzleItem[] startingItems,
            GameObject sealCover,
            ClockPiecePickup clockPiece)
        {
            slots = puzzleSlots;
            initialSlotItems = startingItems;
            rewardSealCover = sealCover;
            rewardClockPiece = clockPiece;
        }

        public void InteractWithSlot(OrderPuzzleSlot slot)
        {
            if (IsSolved || slot == null) return;

            OrderPuzzleItem slotItem = slot.CurrentItem;

            if (HeldItem == null)
            {
                if (slotItem == null) return;
                HeldItem = slotItem;
                slot.SetItem(null);
                HeldItem.gameObject.SetActive(false);
                PlayClip(placeSound);
                FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage($"Segurando: {HeldItem.DisplayName}", 2.2f);
                return;
            }

            // Place or swap held item into slot
            OrderPuzzleItem previousHeld = HeldItem;
            HeldItem = slotItem;
            if (HeldItem != null) HeldItem.gameObject.SetActive(false);

            slot.SetItem(previousHeld);
            PlayClip(placeSound);

            if (HeldItem != null)
            {
                FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage($"Segurando: {HeldItem.DisplayName}", 2.2f);
            }

            CheckSolution();
        }

        private void CheckSolution()
        {
            if (IsSolved || HeldItem != null || slots == null || slots.Length == 0) return;

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null || slots[i].CurrentItem == null) return;
                if (slots[i].CurrentItem.CorrectSlotIndex != slots[i].SlotIndex) return;
            }

            SolvePuzzle(showFeedback: true);
        }

        private void SolvePuzzle(bool showFeedback)
        {
            IsSolved = true;
            HeldItem = null;

            if (rewardSealCover != null) rewardSealCover.SetActive(false);
            if (rewardClockPiece != null) rewardClockPiece.gameObject.SetActive(true);

            if (showFeedback)
            {
                PlayClip(solvedSound);
                FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage(solvedMessage, 4f);
            }

            Debug.Log("[OrderPuzzleManager] Puzzle do Quarto da Filha resolvido!");
        }

        public void RestoreSolvedState(bool pieceAlreadyCollected)
        {
            IsSolved = true;
            HeldItem = null;

            // Snap each item to its solved slot visually
            if (initialSlotItems != null && slots != null)
            {
                for (int i = 0; i < initialSlotItems.Length; i++)
                {
                    OrderPuzzleItem item = initialSlotItems[i];
                    if (item == null) continue;
                    int idx = item.CorrectSlotIndex;
                    if (idx >= 0 && idx < slots.Length && slots[idx] != null)
                    {
                        slots[idx].SetItem(item);
                    }
                }
            }

            if (rewardSealCover != null) rewardSealCover.SetActive(false);
            if (rewardClockPiece != null) rewardClockPiece.gameObject.SetActive(!pieceAlreadyCollected);
        }

        private void PlayClip(AudioClip clip)
        {
            if (clip != null && _audioSource != null) _audioSource.PlayOneShot(clip, 0.85f);
        }
    }
}
