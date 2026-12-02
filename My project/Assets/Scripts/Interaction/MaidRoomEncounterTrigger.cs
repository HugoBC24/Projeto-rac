using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ProjectRac.Player;
using ProjectRac.UI;

namespace ProjectRac.Interaction
{
    /// <summary>
    /// One-shot encounter when entering Quarto da Maid for the first time:
    /// plates briefly levitate before crashing and shattering on the floor, then the Caretaker's angry VN dialogue plays.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class MaidRoomEncounterTrigger : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private VisualNovelDialogueUI visualNovelUI;
        [SerializeField] private Transform[] intactPlates;
        [SerializeField] private GameObject shatteredShardsRoot;

        [Header("Poltergeist Timing")]
        [SerializeField] private float floatDuration = 0.90f;
        [SerializeField] private float slamDuration = 0.16f;
        [SerializeField] private float postShatterPause = 0.25f;
        [SerializeField] private float floatHeightMin = 0.80f;
        [SerializeField] private float floatHeightMax = 1.25f;

        [Header("Audio")]
        [SerializeField] private AudioClip platesShatterSound;

        [Header("Visual Novel Dialogue")]
        [SerializeField] private List<VisualNovelDialogueLine> encounterDialogues = new List<VisualNovelDialogueLine>();

        public bool HasTriggered => _hasTriggered;
        public bool PlatesShattered => _platesShattered;

        private bool _hasTriggered;
        private bool _platesShattered;
        private AudioSource _audioSource;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.spatialBlend = 0.6f;
                _audioSource.playOnAwake = false;
            }

            if (shatteredShardsRoot != null && !_platesShattered)
            {
                shatteredShardsRoot.SetActive(false);
            }
        }

        public void Configure(
            VisualNovelDialogueUI vnUI,
            Transform[] plates,
            GameObject shardsRoot,
            AudioClip shatterClip,
            List<VisualNovelDialogueLine> dialogues)
        {
            visualNovelUI = vnUI;
            intactPlates = plates;
            shatteredShardsRoot = shardsRoot;
            platesShatterSound = shatterClip;
            encounterDialogues = dialogues ?? new List<VisualNovelDialogueLine>();
        }

        public void MarkAlreadyTriggered()
        {
            _hasTriggered = true;
            ApplyShatteredVisuals();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_hasTriggered) return;
            if (!IsPlayerCollider(other)) return;

            TriggerEncounter();
        }

        public void TriggerEncounter()
        {
            if (_hasTriggered) return;
            _hasTriggered = true;
            StartCoroutine(PoltergeistSequenceRoutine());
        }

        private IEnumerator PoltergeistSequenceRoutine()
        {
            int count = intactPlates != null ? intactPlates.Length : 0;
            Vector3[] startPositions = new Vector3[count];
            float[] targetHeights = new float[count];
            float[] seeds = new float[count];

            for (int i = 0; i < count; i++)
            {
                if (intactPlates[i] == null) continue;
                startPositions[i] = intactPlates[i].position;
                targetHeights[i] = Mathf.Lerp(floatHeightMin, floatHeightMax, (i % 3) * 0.5f);
                seeds[i] = i * 1.7f + 0.5f;
            }

            // Phase 1: Plates levitate and wobble eerily
            float elapsed = 0f;
            while (elapsed < floatDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, floatDuration));
                float eased = 1f - Mathf.Pow(1f - t, 2f);

                for (int i = 0; i < count; i++)
                {
                    if (intactPlates[i] == null) continue;
                    float wobble = Mathf.Sin((elapsed * 9f) + seeds[i]) * 0.05f;
                    intactPlates[i].position = startPositions[i] + new Vector3(wobble, targetHeights[i] * eased, wobble * 0.6f);
                    intactPlates[i].Rotate(new Vector3(40f, 95f, 30f) * Time.deltaTime, Space.Self);
                }
                yield return null;
            }

            // Phase 2: Violent slam down toward floor
            Vector3[] peakPositions = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                if (intactPlates[i] != null) peakPositions[i] = intactPlates[i].position;
            }

            elapsed = 0f;
            while (elapsed < slamDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, slamDuration));
                float slamEase = t * t;
                for (int i = 0; i < count; i++)
                {
                    if (intactPlates[i] == null) continue;
                    Vector3 floorPos = new Vector3(startPositions[i].x, startPositions[i].y - 0.72f, startPositions[i].z);
                    intactPlates[i].position = Vector3.Lerp(peakPositions[i], floorPos, slamEase);
                }
                yield return null;
            }

            // Phase 3: Shatter into shards + play ceramic shatter SFX
            ApplyShatteredVisuals();
            if (platesShatterSound != null && _audioSource != null)
            {
                _audioSource.PlayOneShot(platesShatterSound, 0.95f);
            }

            if (postShatterPause > 0f)
            {
                yield return new WaitForSeconds(postShatterPause);
            }

            // Phase 4: Start Caretaker's angry VN dialogue
            if (visualNovelUI == null)
            {
                visualNovelUI = FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
            }

            if (visualNovelUI != null && encounterDialogues != null && encounterDialogues.Count > 0)
            {
                visualNovelUI.StartDialogue(encounterDialogues);
            }
        }

        private void ApplyShatteredVisuals()
        {
            _platesShattered = true;
            if (intactPlates != null)
            {
                for (int i = 0; i < intactPlates.Length; i++)
                {
                    if (intactPlates[i] != null) intactPlates[i].gameObject.SetActive(false);
                }
            }

            if (shatteredShardsRoot != null)
            {
                shatteredShardsRoot.SetActive(true);
            }
        }

        private static bool IsPlayerCollider(Collider col)
        {
            if (col == null) return false;
            return col.CompareTag("Player") || col.GetComponentInParent<FirstPersonController>() != null;
        }
    }
}
