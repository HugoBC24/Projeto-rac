using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ProjectRac.Inventory;
using ProjectRac.UI;

namespace ProjectRac.Puzzle
{
    /// <summary>
    /// Coordinates the 3-candlestick fixed-sequence puzzle (1 -> 2 -> 3) spread around the mansion.
    /// Pulling out of order resets all pulled levers; solving unlocks the 3rd Clock Piece in the Hall.
    /// </summary>
    public class CandlestickPuzzleManager : MonoBehaviour
    {
        public const string RewardClockPieceId = "clock_piece_candlesticks";
        public const string RewardKeyId = "key_quarto_maid";

        [Header("Mechanism Candlesticks (Order 1 -> 2 -> 3)")]
        [SerializeField] private CandlestickInteractable[] mechanismCandlesticks = new CandlestickInteractable[3];

        [Header("Timing")]
        [SerializeField] private float wrongOrderResetDelay = 0.75f;

        [Header("Reward (Hall Reliquary)")]
        [SerializeField] private GameObject rewardSealCover;
        [SerializeField] private ClockPiecePickup rewardClockPiece;
        [SerializeField] private KeyItemPickup rewardKeyPickup;

        [Header("Feedback Messages")]
        [SerializeField] private string wrongOrderMessage = "A ordem esta incorreta... os casticais voltaram ao lugar.";
        [SerializeField] private string solvedMessage = "Os tres casticais destravaram um compartimento secreto no Hall!";

        [Header("Audio (Optional)")]
        [SerializeField] private AudioClip stepSuccessSound;
        [SerializeField] private AudioClip resetSound;
        [SerializeField] private AudioClip solvedSound;

        public bool IsSolved { get; private set; }
        public bool IsResetting { get; private set; }
        public int CurrentStep => _currentStep;

        private int _currentStep;
        private AudioSource _audioSource;
        private readonly HashSet<CandlestickInteractable> _pulledInCurrentAttempt = new HashSet<CandlestickInteractable>();

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.spatialBlend = 0f;
                _audioSource.playOnAwake = false;
            }

            SyncMechanismCandlesticksFromScene();
        }

        public void SyncMechanismCandlesticksFromScene()
        {
            var all = FindObjectsByType<CandlestickInteractable>(FindObjectsInactive.Include);
            var activeMechs = new List<CandlestickInteractable>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].IsMechanism) activeMechs.Add(all[i]);
            }

            if (activeMechs.Count > 0)
            {
                activeMechs.Sort((a, b) => a.SequenceOrder.CompareTo(b.SequenceOrder));
                mechanismCandlesticks = activeMechs.ToArray();
            }
        }

        private void Start()
        {
            if (IsSolved) return;

            if (rewardClockPiece != null) rewardClockPiece.gameObject.SetActive(false);
            if (rewardKeyPickup != null) rewardKeyPickup.gameObject.SetActive(false);
            if (rewardSealCover != null) rewardSealCover.SetActive(true);
        }

        public void Configure(
            CandlestickInteractable[] mechanisms,
            GameObject sealCover,
            ClockPiecePickup clockPiece,
            KeyItemPickup keyPickup = null)
        {
            mechanismCandlesticks = mechanisms;
            rewardSealCover = sealCover;
            rewardClockPiece = clockPiece;
            rewardKeyPickup = keyPickup;
        }

        public void OnCandlestickPulled(CandlestickInteractable candlestick)
        {
            if (IsSolved || IsResetting || candlestick == null) return;

            _pulledInCurrentAttempt.Add(candlestick);

            int expectedOrder = _currentStep + 1;
            if (candlestick.IsMechanism && candlestick.SequenceOrder == expectedOrder)
            {
                _currentStep++;
                int total = mechanismCandlesticks != null && mechanismCandlesticks.Length > 0
                    ? mechanismCandlesticks.Length
                    : 3;

                if (_currentStep >= total)
                {
                    SolvePuzzle(showFeedback: true);
                }
                else
                {
                    PlayClip(stepSuccessSound);
                }
                return;
            }

            StartCoroutine(ResetSequenceRoutine());
        }

        private IEnumerator ResetSequenceRoutine()
        {
            IsResetting = true;
            yield return new WaitForSeconds(wrongOrderResetDelay);

            _currentStep = 0;
            if (mechanismCandlesticks != null)
            {
                for (int i = 0; i < mechanismCandlesticks.Length; i++)
                {
                    if (mechanismCandlesticks[i] != null)
                    {
                        mechanismCandlesticks[i].ResetLever();
                    }
                }
            }

            foreach (var pulled in _pulledInCurrentAttempt)
            {
                if (pulled != null) pulled.ResetLever();
            }
            _pulledInCurrentAttempt.Clear();

            PlayClip(resetSound);
            FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage(wrongOrderMessage, 3.2f);
            IsResetting = false;
        }

        private void SolvePuzzle(bool showFeedback)
        {
            IsSolved = true;
            IsResetting = false;

            if (mechanismCandlesticks != null)
            {
                for (int i = 0; i < mechanismCandlesticks.Length; i++)
                {
                    if (mechanismCandlesticks[i] != null)
                    {
                        mechanismCandlesticks[i].SetLockedSolvedImmediate();
                    }
                }
            }

            if (rewardSealCover != null) rewardSealCover.SetActive(false);
            if (rewardClockPiece != null) rewardClockPiece.gameObject.SetActive(true);
            if (rewardKeyPickup != null) rewardKeyPickup.gameObject.SetActive(true);

            if (showFeedback)
            {
                PlayClip(solvedSound);
                FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage(solvedMessage, 4.5f);
            }

            Debug.Log("[CandlestickPuzzleManager] Puzzle dos 3 casticais resolvido! Peca de Relogio e Chave do Quarto da Empregada liberadas no Hall.");
        }

        public void RestoreSolvedState(bool pieceAlreadyCollected, bool keyAlreadyCollected = false)
        {
            IsSolved = true;
            IsResetting = false;
            _currentStep = mechanismCandlesticks != null ? mechanismCandlesticks.Length : 3;

            if (mechanismCandlesticks != null)
            {
                for (int i = 0; i < mechanismCandlesticks.Length; i++)
                {
                    if (mechanismCandlesticks[i] != null)
                    {
                        mechanismCandlesticks[i].SetLockedSolvedImmediate();
                    }
                }
            }

            if (rewardSealCover != null) rewardSealCover.SetActive(false);
            if (rewardClockPiece != null) rewardClockPiece.gameObject.SetActive(!pieceAlreadyCollected);
            if (rewardKeyPickup != null) rewardKeyPickup.gameObject.SetActive(!keyAlreadyCollected);
        }

        private void PlayClip(AudioClip clip)
        {
            if (clip != null && _audioSource != null)
            {
                _audioSource.PlayOneShot(clip, 0.85f);
            }
        }
    }
}
