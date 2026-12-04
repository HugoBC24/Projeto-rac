using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using ProjectRac.Enemy;
using ProjectRac.Inventory;
using ProjectRac.Player;
using ProjectRac.Puzzle;
using ProjectRac.UI;

namespace ProjectRac.Interaction
{
    /// <summary>
    /// Orchestrates the climactic Boss Defeat & Mansion Escape finale:
    /// 1) Blue spectral ash burst + Cuidadora's final dialogue line on Boss death;
    /// 2) Drops Golden Entrance Key at the Attic center and re-opens the Attic hatch/ladder;
    /// 3) On Golden Key pickup: fluid close-up camera on Attic_GrandClock spinning frenetically;
    /// 4) Activates CollapseCameraShake during the run downstairs;
    /// 5) Unlocking Door_MainEntrance fades cleanly to white and loads EndCutscene.
    /// </summary>
    public class BossDefeatEscapeDirector : MonoBehaviour
    {
        public const string GoldenEntranceKeyId = "key_saida_principal";

        [Header("Scene References")]
        [SerializeField] private EnemyHealth bossHealth;
        [SerializeField] private BossTopDownPhaseController topDownPhase;
        [SerializeField] private AtticHatchLadder atticHatch;
        [SerializeField] private AtticGrandClock grandClock;
        [SerializeField] private DoorController mainEntranceDoor;
        [SerializeField] private VisualNovelDialogueUI visualNovelUI;

        [Header("Visual & Audio")]
        [SerializeField] private Sprite bossPortrait;
        [SerializeField] private AudioClip bossVoiceClip;
        [SerializeField] private AudioClip keyDropSound;
        [SerializeField] private AudioClip collapseRumbleSound;
        [SerializeField] private Vector3 keyDropPosition = new Vector3(-1.00f, 7.98f, 0.00f);
        [SerializeField] private float clockCloseupDuration = 2.4f;
        [SerializeField] private float cameraGlideDuration = 0.85f;
        [Header("Escape Countdown & Collapse Holes")]
        [SerializeField] private float escapeTimeLimit = 20f;
        [SerializeField] private GameObject escapeHolesRoot;
        [SerializeField] private GameObject[] escapeFloorPlugs;
        [SerializeField] private string endCutsceneSceneName = "EndCutscene";

        public bool BossDefeated { get; private set; }
        public bool EscapeActive { get; private set; }
        public bool IsCountdownRunning => _countdownRunning;
        public float RemainingEscapeTime => _remainingEscapeTime;
        public KeyItemPickup DroppedGoldenKey => _droppedKey;

        private KeyItemPickup _droppedKey;
        private AudioSource _audioSource;
        private Camera _closeupCamera;
        private TMP_Text _escapeTimerText;
        private float _remainingEscapeTime;
        private bool _countdownRunning;
        private bool _loadingEnding;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.spatialBlend = 0f;
                _audioSource.playOnAwake = false;
            }
            ResolveReferences();
            if (escapeHolesRoot != null) escapeHolesRoot.SetActive(false);
            SetFloorPlugsActive(true);
        }

        private void SetFloorPlugsActive(bool active)
        {
            if (escapeFloorPlugs == null) return;
            for (int i = 0; i < escapeFloorPlugs.Length; i++)
            {
                if (escapeFloorPlugs[i] != null) escapeFloorPlugs[i].SetActive(active);
            }
        }

        private void Update()
        {
            if (!_countdownRunning || _loadingEnding) return;

            _remainingEscapeTime -= Time.deltaTime;
            if (_escapeTimerText != null)
            {
                float shown = Mathf.Max(0f, _remainingEscapeTime);
                _escapeTimerText.text = $"FUJA! {shown:0.0}s";
                _escapeTimerText.color = shown <= 6f
                    ? new Color(1.0f, 0.22f, 0.22f, 1f)
                    : new Color(0.98f, 0.94f, 0.84f, 1f);
            }

            if (_remainingEscapeTime <= 0f)
            {
                _countdownRunning = false;
                if (_escapeTimerText != null) _escapeTimerText.gameObject.SetActive(false);

                var player = GameObject.FindWithTag("Player") ?? GameObject.Find("Player");
                var fpsCam = player != null ? player.GetComponentInChildren<Camera>(true) : null;
                fpsCam?.GetComponent<CollapseCameraShake>()?.StopCollapseShake();

                var health = player != null ? player.GetComponent<PlayerHealth>() : FindAnyObjectByType<PlayerHealth>();
                if (health != null && !health.IsDead)
                {
                    health.TakeDamage(9999f, health.transform.position, Vector3.down);
                }
            }
        }

        private void OnEnable()
        {
            ResolveReferences();
            if (bossHealth != null) bossHealth.OnDeath += HandleBossDefeated;
            if (mainEntranceDoor != null) mainEntranceDoor.OnDoorUnlocked += HandleMainDoorUnlocked;
        }

        private void OnDisable()
        {
            if (bossHealth != null) bossHealth.OnDeath -= HandleBossDefeated;
            if (mainEntranceDoor != null) mainEntranceDoor.OnDoorUnlocked -= HandleMainDoorUnlocked;
            if (_droppedKey != null) _droppedKey.OnCollected -= HandleGoldenKeyCollected;
        }

        public void Configure(
            EnemyHealth bossHp,
            BossTopDownPhaseController phaseCtrl,
            AtticHatchLadder hatch,
            AtticGrandClock clock,
            DoorController entranceDoor,
            VisualNovelDialogueUI vnUI,
            Sprite portrait,
            AudioClip voice,
            AudioClip keyClip,
            AudioClip rumbleClip)
        {
            bossHealth = bossHp;
            topDownPhase = phaseCtrl;
            atticHatch = hatch;
            grandClock = clock;
            mainEntranceDoor = entranceDoor;
            visualNovelUI = vnUI;
            bossPortrait = portrait;
            bossVoiceClip = voice;
            keyDropSound = keyClip;
            collapseRumbleSound = rumbleClip;
        }

        private void ResolveReferences()
        {
            if (topDownPhase == null) topDownPhase = GetComponent<BossTopDownPhaseController>();
            if (bossHealth == null) bossHealth = GetComponentInChildren<EnemyHealth>(true);
            if (atticHatch == null) atticHatch = GetComponentInChildren<AtticHatchLadder>(true);
            if (grandClock == null) grandClock = FindAnyObjectByType<AtticGrandClock>(FindObjectsInactive.Include);
            if (visualNovelUI == null) visualNovelUI = FindAnyObjectByType<VisualNovelDialogueUI>(FindObjectsInactive.Include);
            if (mainEntranceDoor == null)
            {
                var doorObj = GameObject.Find("Door_MainEntrance");
                if (doorObj != null) mainEntranceDoor = doorObj.GetComponentInChildren<DoorController>(true);
            }
        }

        private void HandleBossDefeated()
        {
            if (BossDefeated) return;
            BossDefeated = true;

            topDownPhase?.RecycleAllOrbs();
            RecycleAllCutleryProjectiles();

            Vector3 deathPos = bossHealth != null ? bossHealth.transform.position + Vector3.up * 1.1f : keyDropPosition;
            SpawnBlueSpectralAshes(deathPos);

            var lines = new List<VisualNovelDialogueLine>
            {
                new VisualNovelDialogueLine
                {
                    speakerName = "Cuidadora",
                    speakerNameColor = new Color(0.70f, 0.85f, 1.0f, 1f),
                    text = "Se esta casa... n\u00e3o pode mais me segurar... ent\u00e3o nada aqui merece ficar de p\u00e9... Corra, menina... corra antes que o passado te engula...",
                    characterSprite = bossPortrait,
                    voiceClip = bossVoiceClip,
                    slot = CharacterSlot.Right,
                    keepOtherCharacters = false
                }
            };

            if (visualNovelUI != null)
            {
                visualNovelUI.StartDialogue(lines, SpawnGoldenKeyAndOpenEscape);
            }
            else
            {
                SpawnGoldenKeyAndOpenEscape();
            }
        }

        private void SpawnGoldenKeyAndOpenEscape()
        {
            // Re-open the Attic hatch & ladder so Elita can escape downstairs to Door_MainEntrance
            if (atticHatch != null) atticHatch.DeployLadder(immediate: false);

            // Spawn glowing Golden Entrance Key at the center of the Attic
            GameObject keyObj = new GameObject("ChaveDourada_Entrada");
            keyObj.transform.SetParent(transform, false);
            keyObj.transform.position = keyDropPosition;

            var col = keyObj.AddComponent<BoxCollider>();
            col.size = new Vector3(0.45f, 0.45f, 0.55f);

            GameObject visual = new GameObject("Key_Visual");
            visual.transform.SetParent(keyObj.transform, false);
            Material goldMat = CreateGlowingGoldMaterial();
            CreateBox(visual.transform, "Key_Ring", new Vector3(0f, 0f, -0.14f), new Vector3(0.16f, 0.045f, 0.16f), goldMat);
            CreateBox(visual.transform, "Key_Shaft", new Vector3(0f, 0f, 0.06f), new Vector3(0.045f, 0.038f, 0.28f), goldMat);
            CreateBox(visual.transform, "Key_Teeth1", new Vector3(0.055f, 0f, 0.16f), new Vector3(0.08f, 0.038f, 0.05f), goldMat);
            CreateBox(visual.transform, "Key_Teeth2", new Vector3(0.045f, 0f, 0.08f), new Vector3(0.06f, 0.038f, 0.045f), goldMat);

            var ptObj = new GameObject("GoldenKey_Light");
            ptObj.transform.SetParent(keyObj.transform, false);
            ptObj.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            var pt = ptObj.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1.0f, 0.85f, 0.35f, 1f);
            pt.range = 4.5f;
            pt.intensity = 2.6f;

            _droppedKey = keyObj.AddComponent<KeyItemPickup>();
            _droppedKey.Configure(
                GoldenEntranceKeyId,
                "Chave Dourada da Entrada",
                visual.transform,
                "[E] Pegar Chave Dourada da Entrada",
                "Voce pegou a Chave Dourada da Entrada! Corra para a porta principal!",
                freestandingAnimation: true);
            _droppedKey.OnCollected += HandleGoldenKeyCollected;

            if (keyDropSound != null && _audioSource != null) _audioSource.PlayOneShot(keyDropSound, 0.95f);
        }

        private void HandleGoldenKeyCollected(KeyItemPickup pickup)
        {
            if (EscapeActive) return;
            EscapeActive = true;
            StartCoroutine(ClockFrenzyAndCollapseRoutine());
        }

        private IEnumerator ClockFrenzyAndCollapseRoutine()
        {
            if (grandClock != null) grandClock.StartFreneticSpin(780f);
            if (collapseRumbleSound != null && _audioSource != null) _audioSource.PlayOneShot(collapseRumbleSound, 0.95f);

            // Smooth close-up camera onto Attic_GrandClock dial so player clearly sees the frenetic hands!
            var player = GameObject.FindWithTag("Player") ?? GameObject.Find("Player");
            var fpsCam = player != null ? player.GetComponentInChildren<Camera>(true) : null;
            var input = player != null ? player.GetComponent<PlayerInputHandler>() : null;
            var fps = player != null ? player.GetComponent<FirstPersonController>() : null;
            var look = player != null ? player.GetComponentInChildren<FirstPersonCameraLook>(true) : null;

            if (grandClock != null && fpsCam != null)
            {
                if (input != null) { input.ClearBufferedInputs(); input.enabled = false; }
                if (fps != null) fps.enabled = false;
                if (look != null) look.enabled = false;

                EnsureCloseupCamera();
                Vector3 startPos = fpsCam.transform.position;
                Quaternion startRot = fpsCam.transform.rotation;

                // Stand right in front of the Attic_GrandClock upper dial face (local +Z faces South into Attic)
                Vector3 dialFocus = grandClock.transform.position + Vector3.up * 1.95f;
                Vector3 closePos = dialFocus + grandClock.transform.forward * 1.65f;
                Quaternion closeRot = Quaternion.LookRotation((dialFocus - closePos).normalized, Vector3.up);

                _closeupCamera.transform.SetPositionAndRotation(startPos, startRot);
                _closeupCamera.fieldOfView = fpsCam.fieldOfView;
                _closeupCamera.enabled = true;
                fpsCam.enabled = false;

                yield return GlideCamera(_closeupCamera.transform, startPos, startRot, closePos, closeRot, cameraGlideDuration);

                // Hold close-up with subtle shake while clock hands spin frantically
                float hold = 0f;
                while (hold < clockCloseupDuration)
                {
                    hold += Time.deltaTime;
                    float jitter = 0.025f;
                    _closeupCamera.transform.position = closePos + new Vector3(
                        (Mathf.PerlinNoise(Time.time * 22f, 1f) - 0.5f) * jitter,
                        (Mathf.PerlinNoise(2f, Time.time * 22f) - 0.5f) * jitter, 0f);
                    yield return null;
                }

                yield return GlideCamera(_closeupCamera.transform, closePos, closeRot, startPos, startRot, cameraGlideDuration * 0.8f);

                fpsCam.enabled = true;
                _closeupCamera.enabled = false;
                if (input != null) { input.ClearBufferedInputs(); input.enabled = true; }
                if (fps != null) fps.enabled = true;
                if (look != null) look.enabled = true;
            }

            // Start continuous collapse camera shake, open floor holes and start 20s escape timer
            BeginCollapseEscapeRun(fpsCam);
        }

        public void BeginCollapseEscapeRun(Camera fpsCam = null)
        {
            EscapeActive = true;
            if (fpsCam == null)
            {
                var p = GameObject.FindWithTag("Player") ?? GameObject.Find("Player");
                fpsCam = p != null ? p.GetComponentInChildren<Camera>(true) : null;
            }

            if (fpsCam != null)
            {
                var shake = fpsCam.GetComponent<CollapseCameraShake>() ?? fpsCam.gameObject.AddComponent<CollapseCameraShake>();
                shake.StartCollapseShake();
            }

            SetFloorPlugsActive(false);
            if (escapeHolesRoot != null) escapeHolesRoot.SetActive(true);

            _remainingEscapeTime = Mathf.Max(5f, escapeTimeLimit);
            _countdownRunning = true;
            EnsureEscapeTimerUI();
            if (_escapeTimerText != null)
            {
                _escapeTimerText.gameObject.SetActive(true);
                _escapeTimerText.text = $"FUJA! {_remainingEscapeTime:0.0}s";
            }

            FindAnyObjectByType<CrosshairHUD>()?.ShowTemporaryMessage("A mansao esta desmoronando! Pule os buracos e corra para a porta principal!", 5.0f);
        }

        private void EnsureEscapeTimerUI()
        {
            if (_escapeTimerText != null) return;
            var hudCanvas = GameObject.Find("HUD_Canvas");
            if (hudCanvas == null) return;

            var go = new GameObject("EscapeCountdownText");
            go.transform.SetParent(hudCanvas.transform, false);
            var txt = go.AddComponent<TextMeshProUGUI>();
            txt.fontSize = 48;
            txt.fontStyle = FontStyles.Bold;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = new Color(0.98f, 0.94f, 0.84f, 1f);
            txt.raycastTarget = false;

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -36f);
            rt.sizeDelta = new Vector2(520f, 70f);
            _escapeTimerText = txt;
        }

        private void HandleMainDoorUnlocked()
        {
            if (_loadingEnding) return;
            _loadingEnding = true;
            _countdownRunning = false;
            if (_escapeTimerText != null) _escapeTimerText.gameObject.SetActive(false);
            StartCoroutine(FadeToWhiteAndLoadEndingRoutine());
        }

        private IEnumerator FadeToWhiteAndLoadEndingRoutine()
        {
            var player = GameObject.FindWithTag("Player") ?? GameObject.Find("Player");
            var fpsCam = player != null ? player.GetComponentInChildren<Camera>(true) : null;
            fpsCam?.GetComponent<CollapseCameraShake>()?.StopCollapseShake();

            var input = player != null ? player.GetComponent<PlayerInputHandler>() : null;
            var fps = player != null ? player.GetComponent<FirstPersonController>() : null;
            if (input != null) input.enabled = false;
            if (fps != null) fps.enabled = false;

            // Create full-screen white fade overlay
            var canvasObj = new GameObject("WhiteFadeCanvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;
            var imgObj = new GameObject("WhiteFade");
            imgObj.transform.SetParent(canvasObj.transform, false);
            var rt = imgObj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = imgObj.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0f);

            float t = 0f;
            const float fadeDur = 1.0f;
            while (t < fadeDur)
            {
                t += Time.unscaledDeltaTime;
                img.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / fadeDur));
                yield return null;
            }
            img.color = Color.white;
            yield return new WaitForSecondsRealtime(0.15f);

            SceneManager.LoadScene(endCutsceneSceneName);
        }

        private static IEnumerator GlideCamera(Transform cam, Vector3 p0, Quaternion r0, Vector3 p1, Quaternion r1, float dur)
        {
            float elapsed = 0f;
            float safeDur = Mathf.Max(0.15f, dur);
            while (elapsed < safeDur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / safeDur);
                float ease = u * u * (3f - 2f * u);
                cam.SetPositionAndRotation(Vector3.Lerp(p0, p1, ease), Quaternion.Slerp(r0, r1, ease));
                yield return null;
            }
            cam.SetPositionAndRotation(p1, r1);
        }

        private void EnsureCloseupCamera()
        {
            if (_closeupCamera != null) return;
            var obj = new GameObject("ClockCloseupCamera");
            obj.transform.SetParent(transform, false);
            _closeupCamera = obj.AddComponent<Camera>();
            _closeupCamera.depth = 6f;
            _closeupCamera.enabled = false;
        }

        private static void RecycleAllCutleryProjectiles()
        {
            foreach (var p in FindObjectsByType<EnemyProjectile>(FindObjectsInactive.Exclude))
                p.Recycle();
        }

        private static void SpawnBlueSpectralAshes(Vector3 pos)
        {
            var go = new GameObject("BossSpectralAshes");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 2.6f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 0.80f, 1f, 0.95f), new Color(0.15f, 0.35f, 0.95f, 0.7f));
            main.gravityModifier = -0.25f; // Floats upward like spectral ashes
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 95) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.85f;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            if (rend != null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                rend.sharedMaterial = new Material(sh) { color = new Color(0.55f, 0.86f, 1f, 1f) };
            }
            ps.Play();
            Destroy(go, 5.5f);
        }

        private static Material CreateGlowingGoldMaterial()
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var mat = new Material(sh);
            Color c = new Color(1.0f, 0.86f, 0.30f, 1f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            else mat.color = c;
            return mat;
        }

        private static void CreateBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(parent, false);
            b.transform.localPosition = pos;
            b.transform.localScale = scale;
            Destroy(b.GetComponent<Collider>());
            b.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
