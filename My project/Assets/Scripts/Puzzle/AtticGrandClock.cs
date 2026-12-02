using UnityEngine;
using UnityEngine.Events;
using ProjectRac.Interaction;
using ProjectRac.Inventory;
using ProjectRac.UI;

namespace ProjectRac.Puzzle
{
    /// <summary>
    /// Giant Grandfather Clock in the Attic where the player inserts the 3 Clock Pieces.
    /// Completing all 3 pieces animates the hands/pendulum and invokes onClockCompleted (for Boss encounter).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class AtticGrandClock : MonoBehaviour, IInteractable
    {
        public const int RequiredPieces = 3;

        [Header("Visual Slots (3 Real Golden Pieces from relogio.blend)")]
        [SerializeField] private GameObject[] gearSlotVisuals = new GameObject[RequiredPieces];
        [SerializeField] private string[] slotPieceIds = new[]
        {
            "clock_piece_candlesticks",
            "clock_piece_daughter_room",
            "clock_piece_library"
        };
        [SerializeField] private Transform minuteHand;
        [SerializeField] private Transform hourHand;
        [SerializeField] private Transform pendulumPivot;

        [Header("Events & Audio")]
        [SerializeField] private AudioClip placeGearSound;
        [SerializeField] private AudioClip completedSound;
        [SerializeField] private AtticBossEncounterDirector bossDirector;
        [SerializeField] private UnityEvent onClockCompleted;

        public int PlacedPieces { get; private set; }
        public bool IsCompleted => PlacedPieces >= RequiredPieces;

        private readonly bool[] _placedSlots = new bool[RequiredPieces];
        private AudioSource _audioSource;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.spatialBlend = 0.85f;
                _audioSource.playOnAwake = false;
            }

            SyncGearVisuals();
        }

        private void Update()
        {
            if (!IsCompleted) return;

            if (minuteHand != null) minuteHand.Rotate(0f, 0f, -90f * Time.deltaTime, Space.Self);
            if (hourHand != null) hourHand.Rotate(0f, 0f, -15f * Time.deltaTime, Space.Self);
            if (pendulumPivot != null)
            {
                float swing = Mathf.Sin(Time.time * 3.2f) * 18f;
                pendulumPivot.localRotation = Quaternion.Euler(0f, 0f, swing);
            }
        }

        public void Configure(GameObject[] gearSlots, Transform minute, Transform hour, Transform pendulum, AtticBossEncounterDirector director = null)
        {
            gearSlotVisuals = gearSlots;
            minuteHand = minute;
            hourHand = hour;
            pendulumPivot = pendulum;
            if (director != null) bossDirector = director;
            SyncGearVisuals();
        }

        public string GetInteractionPrompt()
        {
            if (IsCompleted) return "";

            var inv = FindAnyObjectByType<PlayerKeyItemInventory>();
            int owned = inv != null ? inv.ClockPieceCount : 0;
            if (owned > PlacedPieces)
            {
                return $"[E] Encaixar Peca no Relogio ({PlacedPieces}/{RequiredPieces})";
            }

            return $"[E] Examinar Relogio ({PlacedPieces}/{RequiredPieces})";
        }

        public void Interact()
        {
            if (IsCompleted) return;

            var inv = FindAnyObjectByType<PlayerKeyItemInventory>();
            int owned = inv != null ? inv.ClockPieceCount : 0;

            if (owned <= PlacedPieces)
            {
                FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage(
                    $"O mecanismo esta incompleto ({PlacedPieces}/{RequiredPieces} pecas).",
                    3.0f);
                return;
            }

            int slotIdx = PickNextSlotIndex(inv);
            if (slotIdx >= 0 && slotIdx < _placedSlots.Length) _placedSlots[slotIdx] = true;
            PlacedPieces = Mathf.Clamp(PlacedPieces + 1, 0, RequiredPieces);
            SyncGearVisuals();

            if (IsCompleted)
            {
                PlayClip(completedSound);
                FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage(
                    "Todas as pecas foram encaixadas! As engrenagens do relogio comecaram a girar...",
                    4.5f);
                bossDirector?.BeginBossEncounter();
                onClockCompleted?.Invoke();
                Debug.Log("[AtticGrandClock] Todas as 3 pecas encaixadas no Relogio do Sotao!");
            }
            else
            {
                PlayClip(placeGearSound);
                FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage(
                    $"Peca encaixada no relogio ({PlacedPieces}/{RequiredPieces}).",
                    2.8f);
            }
        }

        public void RestoreState(int placedCount)
        {
            PlacedPieces = Mathf.Clamp(placedCount, 0, RequiredPieces);
            for (int i = 0; i < _placedSlots.Length; i++)
            {
                _placedSlots[i] = i < PlacedPieces;
            }
            SyncGearVisuals();
        }

        private int PickNextSlotIndex(PlayerKeyItemInventory inv)
        {
            if (inv != null && slotPieceIds != null)
            {
                int count = Mathf.Min(slotPieceIds.Length, _placedSlots.Length);
                for (int i = 0; i < count; i++)
                {
                    if (!_placedSlots[i] && inv.HasItem(slotPieceIds[i]))
                    {
                        return i;
                    }
                }
            }

            for (int i = 0; i < _placedSlots.Length; i++)
            {
                if (!_placedSlots[i]) return i;
            }
            return -1;
        }

        private void SyncGearVisuals()
        {
            if (gearSlotVisuals == null) return;
            bool anySlotTracked = false;
            for (int i = 0; i < _placedSlots.Length; i++)
            {
                if (_placedSlots[i]) { anySlotTracked = true; break; }
            }

            for (int i = 0; i < gearSlotVisuals.Length; i++)
            {
                if (gearSlotVisuals[i] != null)
                {
                    bool active = anySlotTracked ? (i < _placedSlots.Length && _placedSlots[i]) : (i < PlacedPieces);
                    gearSlotVisuals[i].SetActive(active);
                }
            }
        }

        private void PlayClip(AudioClip clip)
        {
            if (clip != null && _audioSource != null)
            {
                _audioSource.PlayOneShot(clip, 0.9f);
            }
        }
    }
}
