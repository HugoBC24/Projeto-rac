using System.Collections;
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

        [Header("Mechanism Candlesticks (Order 1 -> 2 -> 3)")]
        [SerializeField] private CandlestickInteractable[] mechanismCandlesticks = new CandlestickInteractable[3];

        [Header("Timing")]
        [SerializeField] private float wrongOrderResetDelay = 0.75f;

        [Header("Reward (Hall Reliquary)")]
        [SerializeField] private GameObject rewardSealCover;
        [SerializeField] private ClockPiecePickup rewardClockPiece;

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

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.spatialBlend = 0f;
                _audioSource.playOnAwake = false;
            }
        }

        private void Start()
        {
            if (IsSolved) return;

            if (rewardClockPiece != null) rewardClockPiece.gameObject.SetActive(false);
            if (rewardSealCover != null) rewardSealCover.SetActive(true);
        }

        public void Configure(
            CandlestickInteractable[] mechanisms,
            GameObject sealCover,
            ClockPiecePickup clockPiece)
        {
            mechanismCandlesticks = mechanisms;
            rewardSealCover = sealCover;
            rewardClockPiece = clockPiece;
        }

        public void OnCandlestickPulled(CandlestickInteractable candlestick)
        {
            if (IsSolved || IsResetting || candlestick == null) return;

            int expectedOrder = _currentStep + 1;
            if (candlestick.SequenceOrder == expectedOrder)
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
                    FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage(
                        $"Um mecanismo ecoou pelas paredes... ({_currentStep}/{total})",
                        2.8f);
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

            if (showFeedback)
            {
                PlayClip(solvedSound);
                FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage(solvedMessage, 4.5f);
            }

            Debug.Log("[CandlestickPuzzleManager] Puzzle dos 3 casticais resolvido! 3a Peca de Relogio liberada no Hall.");
        }

        public void RestoreSolvedState(bool pieceAlreadyCollected)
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
