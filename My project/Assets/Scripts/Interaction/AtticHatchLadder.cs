using System.Collections;
using UnityEngine;
using ProjectRac.Inventory;
using ProjectRac.UI;

namespace ProjectRac.Interaction
{
    /// <summary>
    /// Attic ceiling hatch with hanging pull cord and smoothly unfolding retractable wooden ladder.
    /// 2-step interaction: 1st E unlocks with key; 2nd E pulls the cord, swinging the hatch open
    /// and smoothly lowering/extending the wooden ladder down to Floor 2 without teleporting.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class AtticHatchLadder : MonoBehaviour, IInteractable
    {
        public const string AtticKeyId = "key_sotao";

        [Header("Lock & Key")]
        [SerializeField] private string requiredKeyId = AtticKeyId;
        [SerializeField] private bool isLocked = true;
        [SerializeField] private string lockedPrompt = "[E] Puxar Fio (Trancado)";
        [SerializeField] private string unlockPrompt = "[E] Usar Chave";
        [SerializeField] private string pullCordPrompt = "[E] Puxar Fio";
        [SerializeField] private string lockedMessage = "Esta trancado. Preciso de uma chave.";
        [SerializeField] private string unlockedMessage = "Destrancado! Puxe o fio para baixar a escada.";
        [SerializeField] private string deployedMessage = "A escada desceu.";

        [Header("Hatch & Ladder References")]
        [SerializeField] private Transform hatchPivot;
        [SerializeField] private Collider hatchDoorCollider;
        [SerializeField] private Transform ladderExtendPivot;
        [SerializeField] private Collider walkRampCollider;
        [SerializeField] private Transform pullCordVisual;

        [Header("Animation Timings")]
        [SerializeField] private Vector3 hatchOpenEuler = new Vector3(95f, 0f, 0f);
        [SerializeField] private float hatchOpenDuration = 0.45f;
        [SerializeField] private float ladderExtendDuration = 0.85f;
        [SerializeField] private Vector3 ladderRetractedScale = new Vector3(0.12f, 0.12f, 1f);

        [Header("Audio")]
        [SerializeField] private AudioClip lockedSound;
        [SerializeField] private AudioClip unlockSound;
        [SerializeField] private AudioClip deploySound;
        [SerializeField] private AudioClip slamCloseSound;

        public bool IsLocked => isLocked;
        public bool IsDeployed { get; private set; }
        public bool IsAnimating => _isDeploying;

        private Quaternion _hatchClosedRot;
        private Quaternion _hatchOpenRot;
        private Vector3 _cordRestLocalPos;
        private Vector3 _ladderDeployedLocalPos;
        private Vector3 _ladderRetractedLocalPos;
        private Collider _cordCollider;
        private bool _isDeploying;
        private AudioSource _audioSource;

        private void Awake()
        {
            _cordCollider = GetComponent<Collider>();
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.spatialBlend = 0.85f;
                _audioSource.playOnAwake = false;
            }

            if (hatchPivot != null)
            {
                _hatchClosedRot = hatchPivot.localRotation;
                _hatchOpenRot = _hatchClosedRot * Quaternion.Euler(hatchOpenEuler);
            }

            if (ladderExtendPivot != null)
            {
                _ladderDeployedLocalPos = ladderExtendPivot.localPosition;
                _ladderRetractedLocalPos = _ladderDeployedLocalPos + new Vector3(0f, 0.12f, 0f);
            }

            if (pullCordVisual != null) _cordRestLocalPos = pullCordVisual.localPosition;

            if (!IsDeployed)
            {
                ApplyRetractedState();
            }
        }

        public void Configure(
            Transform hatch,
            Collider doorCollider,
            Transform ladderPivot,
            Collider rampCollider,
            Transform cordVisual)
        {
            hatchPivot = hatch;
            hatchDoorCollider = doorCollider;
            ladderExtendPivot = ladderPivot;
            walkRampCollider = rampCollider;
            pullCordVisual = cordVisual;
        }

        public string GetInteractionPrompt()
        {
            if (IsDeployed || _isDeploying) return "";
            if (isLocked)
            {
                var inv = FindAnyObjectByType<PlayerKeyItemInventory>();
                if (!string.IsNullOrEmpty(requiredKeyId) && inv != null && inv.HasItem(requiredKeyId))
                {
                    return unlockPrompt;
                }
                return lockedPrompt;
            }
            return pullCordPrompt;
        }

        public void Interact()
        {
            if (IsDeployed || _isDeploying) return;

            if (isLocked)
            {
                var inv = FindAnyObjectByType<PlayerKeyItemInventory>();
                if (!string.IsNullOrEmpty(requiredKeyId) && inv != null && inv.HasItem(requiredKeyId))
                {
                    isLocked = false;
                    PlayClip(unlockSound != null ? unlockSound : lockedSound);
                    FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage(unlockedMessage, 3.2f);
                }
                else
                {
                    PlayClip(lockedSound);
                    FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage(lockedMessage, 3.0f);
                }
                return;
            }

            DeployLadder(immediate: false);
        }

        public void DeployLadder(bool immediate)
        {
            if (IsDeployed && !immediate) return;
            isLocked = false;

            if (immediate)
            {
                StopAllCoroutines();
                _isDeploying = false;
                IsDeployed = true;
                ApplyDeployedStateImmediate();
                return;
            }

            if (!_isDeploying)
            {
                StartCoroutine(DeploySequenceRoutine());
            }
        }

        public void CloseAndSealHatch()
        {
            StopAllCoroutines();
            _isDeploying = false;
            IsDeployed = false;
            isLocked = true;
            requiredKeyId = "";
            ApplyRetractedState();
            SetCordVisible(false);
            PlayClip(slamCloseSound != null ? slamCloseSound : lockedSound);
        }

        public void RestoreState(bool unlocked, bool deployed)
        {
            isLocked = !unlocked;
            if (deployed)
            {
                DeployLadder(immediate: true);
            }
            else
            {
                StopAllCoroutines();
                _isDeploying = false;
                IsDeployed = false;
                ApplyRetractedState();
            }
        }

        private IEnumerator DeploySequenceRoutine()
        {
            _isDeploying = true;
            PlayClip(deploySound);

            if (hatchDoorCollider != null) hatchDoorCollider.enabled = false;
            if (ladderExtendPivot != null)
            {
                ladderExtendPivot.gameObject.SetActive(true);
                ladderExtendPivot.localPosition = _ladderRetractedLocalPos;
                ladderExtendPivot.localScale = ladderRetractedScale;
            }
            if (walkRampCollider != null) walkRampCollider.enabled = false;

            // Phase 1: Pull cord down & swing hatch door smoothly open
            float t = 0f;
            float hatchDur = Mathf.Max(0.15f, hatchOpenDuration);
            while (t < hatchDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / hatchDur);
                float ease = u * u * (3f - 2f * u);

                if (hatchPivot != null)
                {
                    hatchPivot.localRotation = Quaternion.Slerp(_hatchClosedRot, _hatchOpenRot, ease);
                }
                if (pullCordVisual != null)
                {
                    pullCordVisual.localPosition = _cordRestLocalPos + new Vector3(0f, -0.22f * Mathf.Sin(u * Mathf.PI), 0f);
                }
                yield return null;
            }
            if (hatchPivot != null) hatchPivot.localRotation = _hatchOpenRot;
            // Hide ONLY the cord child visuals & collider — NEVER disable this GameObject while coroutine is running!
            SetCordVisible(false);

            // Phase 2: Smoothly lower & extend the wooden ladder from the ceiling hatch down to Floor 2
            t = 0f;
            float extDur = Mathf.Max(0.25f, ladderExtendDuration);
            while (t < extDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / extDur);
                float ease = u * u * (3f - 2f * u);

                if (ladderExtendPivot != null)
                {
                    ladderExtendPivot.localPosition = Vector3.Lerp(_ladderRetractedLocalPos, _ladderDeployedLocalPos, ease);
                    ladderExtendPivot.localScale = Vector3.Lerp(ladderRetractedScale, Vector3.one, ease);
                }
                yield return null;
            }

            IsDeployed = true;
            _isDeploying = false;
            ApplyDeployedStateImmediate();
            FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage(deployedMessage, 3.0f);
        }

        private void ApplyRetractedState()
        {
            if (hatchPivot != null) hatchPivot.localRotation = _hatchClosedRot;
            if (hatchDoorCollider != null) hatchDoorCollider.enabled = true;
            if (ladderExtendPivot != null)
            {
                ladderExtendPivot.localPosition = _ladderRetractedLocalPos;
                ladderExtendPivot.localScale = ladderRetractedScale;
                ladderExtendPivot.gameObject.SetActive(false);
            }
            if (walkRampCollider != null) walkRampCollider.enabled = false;
            if (pullCordVisual != null) pullCordVisual.localPosition = _cordRestLocalPos;
            SetCordVisible(true);
        }

        private void ApplyDeployedStateImmediate()
        {
            if (hatchPivot != null) hatchPivot.localRotation = _hatchOpenRot;
            if (hatchDoorCollider != null) hatchDoorCollider.enabled = false;
            if (ladderExtendPivot != null)
            {
                ladderExtendPivot.gameObject.SetActive(true);
                ladderExtendPivot.localPosition = _ladderDeployedLocalPos;
                ladderExtendPivot.localScale = Vector3.one;
            }
            if (walkRampCollider != null) walkRampCollider.enabled = true;
            SetCordVisible(false);
        }

        private void SetCordVisible(bool visible)
        {
            if (_cordCollider != null) _cordCollider.enabled = visible;

            Transform visualTarget = pullCordVisual != null ? pullCordVisual : transform;
            if (visualTarget == transform)
            {
                for (int i = 0; i < transform.childCount; i++)
                {
                    transform.GetChild(i).gameObject.SetActive(visible);
                }
            }
            else
            {
                visualTarget.gameObject.SetActive(visible);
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
