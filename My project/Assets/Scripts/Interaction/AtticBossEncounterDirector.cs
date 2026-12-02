using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ProjectRac.Enemy;
using ProjectRac.Player;
using ProjectRac.UI;

namespace ProjectRac.Interaction
{
    /// <summary>
    /// Orchestrates Act IV Boss Fight start when all 3 Clock Pieces are inserted into Attic_GrandClock:
    /// 1) Seals the Attic hatch shut; 2) Smoothly expands the Attic walls into a wide Boss arena;
    /// 3) Spawns/reveals Boss Cuidadora + plays Act IV VN dialogue; 4) Starts Boss combat.
    /// </summary>
    public class AtticBossEncounterDirector : MonoBehaviour
    {
        [Header("Attic Seal & Arena Expansion")]
        [SerializeField] private AtticHatchLadder atticHatch;
        [SerializeField] private Transform wallNorth;
        [SerializeField] private Transform wallWest;
        [SerializeField] private Transform wallEast;
        [SerializeField] private Transform grandClockTransform;
        [SerializeField] private GameObject expandedArenaLightsRoot;
        [SerializeField] private float expansionDuration = 1.65f;
        [SerializeField] private Vector3 wallNorthExpandOffset = new Vector3(0f, 0f, 10.5f);
        [SerializeField] private Vector3 wallWestExpandOffset = new Vector3(-5.0f, 0f, 0f);
        [SerializeField] private Vector3 wallEastExpandOffset = new Vector3(5.0f, 0f, 0f);
        [SerializeField] private AudioClip arenaExpandSound;

        [Header("Boss & Visual Novel Dialogue")]
        [SerializeField] private EnemyRangedAI bossEnemy;
        [SerializeField] private VisualNovelDialogueUI visualNovelUI;
        [SerializeField] private float cameraTurnDuration = 0.65f;
        [SerializeField] private List<VisualNovelDialogueLine> bossIntroDialogues = new List<VisualNovelDialogueLine>();

        public bool HasStarted { get; private set; }
        public bool ArenaExpanded { get; private set; }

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

            if (bossEnemy != null) bossEnemy.gameObject.SetActive(false);
            if (expandedArenaLightsRoot != null) expandedArenaLightsRoot.SetActive(false);
        }

        public void Configure(
            AtticHatchLadder hatch,
            Transform north,
            Transform west,
            Transform east,
            Transform clock,
            GameObject extraLights,
            EnemyRangedAI boss,
            VisualNovelDialogueUI vnUI,
            AudioClip expandClip,
            List<VisualNovelDialogueLine> dialogues)
        {
            atticHatch = hatch;
            wallNorth = north;
            wallWest = west;
            wallEast = east;
            grandClockTransform = clock;
            expandedArenaLightsRoot = extraLights;
            bossEnemy = boss;
            visualNovelUI = vnUI;
            arenaExpandSound = expandClip;
            bossIntroDialogues = dialogues ?? new List<VisualNovelDialogueLine>();
        }

        public void BeginBossEncounter()
        {
            if (HasStarted) return;
            HasStarted = true;
            StartCoroutine(BossIntroSequenceRoutine());
        }

        private IEnumerator BossIntroSequenceRoutine()
        {
            // 1. Seal the Attic hatch so the player cannot retreat downstairs
            if (atticHatch != null) atticHatch.CloseAndSealHatch();

            if (arenaExpandSound != null && _audioSource != null)
            {
                _audioSource.PlayOneShot(arenaExpandSound, 0.95f);
            }

            if (expandedArenaLightsRoot != null) expandedArenaLightsRoot.SetActive(true);

            // 2. Smoothly expand the Attic walls into the wide Boss Arena
            Vector3 northStart = wallNorth != null ? wallNorth.localPosition : Vector3.zero;
            Vector3 westStart = wallWest != null ? wallWest.localPosition : Vector3.zero;
            Vector3 eastStart = wallEast != null ? wallEast.localPosition : Vector3.zero;
            Vector3 clockStart = grandClockTransform != null ? grandClockTransform.position : Vector3.zero;

            Vector3 northTarget = northStart + wallNorthExpandOffset;
            Vector3 westTarget = westStart + wallWestExpandOffset;
            Vector3 eastTarget = eastStart + wallEastExpandOffset;
            Vector3 clockTarget = clockStart + wallNorthExpandOffset;

            float elapsed = 0f;
            float dur = Mathf.Max(0.25f, expansionDuration);
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float ease = u * u * (3f - 2f * u);

                if (wallNorth != null) wallNorth.localPosition = Vector3.Lerp(northStart, northTarget, ease);
                if (wallWest != null) wallWest.localPosition = Vector3.Lerp(westStart, westTarget, ease);
                if (wallEast != null) wallEast.localPosition = Vector3.Lerp(eastStart, eastTarget, ease);
                if (grandClockTransform != null) grandClockTransform.position = Vector3.Lerp(clockStart, clockTarget, ease);
                yield return null;
            }

            if (wallNorth != null) wallNorth.localPosition = northTarget;
            if (wallWest != null) wallWest.localPosition = westTarget;
            if (wallEast != null) wallEast.localPosition = eastTarget;
            if (grandClockTransform != null) grandClockTransform.position = clockTarget;
            ArenaExpanded = true;

            // 3. Reveal Boss Cuidadora in the center of the expanded arena
            Transform playerTransform = ResolvePlayer();
            if (bossEnemy != null)
            {
                bossEnemy.gameObject.SetActive(true);
                if (playerTransform != null) bossEnemy.EnterEncounterIdle(playerTransform);
            }

            // 4. Turn camera toward Boss and play Act IV Visual Novel Dialogue
            if (playerTransform != null && bossEnemy != null)
            {
                Vector3 focus = bossEnemy.transform.position + Vector3.up * 1.55f;
                SmoothCameraTurn.TurnToTarget(
                    this,
                    playerTransform,
                    focus,
                    cameraTurnDuration,
                    2f,
                    () => StartBossDialogue(playerTransform));
            }
            else
            {
                StartBossDialogue(playerTransform);
            }
        }

        private void StartBossDialogue(Transform playerTransform)
        {
            if (visualNovelUI == null)
            {
                visualNovelUI = FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
            }

            if (visualNovelUI != null && bossIntroDialogues != null && bossIntroDialogues.Count > 0)
            {
                visualNovelUI.StartDialogue(bossIntroDialogues, () => StartBossCombat(playerTransform));
            }
            else
            {
                StartBossCombat(playerTransform);
            }
        }

        private void StartBossCombat(Transform playerTransform)
        {
            if (bossEnemy != null && playerTransform != null)
            {
                bossEnemy.StartRelentlessChase(playerTransform);
            }
        }

        private static Transform ResolvePlayer()
        {
            var p = GameObject.FindWithTag("Player") ?? GameObject.Find("Player");
            return p != null ? p.transform : null;
        }
    }
}
