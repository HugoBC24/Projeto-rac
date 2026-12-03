using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using ProjectRac.Enemy;
using ProjectRac.Player;
using ProjectRac.UI;
using ProjectRac.Weapons;

namespace ProjectRac.Interaction
{
    /// <summary>
    /// At 70% Boss HP, transitions smoothly (fluid camera glide, zero snap) into a top-down
    /// Touhou-style bullet-hell phase: Boss becomes invulnerable in the center of the Attic,
    /// Protagonista 3D model is revealed, shooting is disabled, and the player dodges glowing
    /// danmaku patterns for a configurable duration (default 15s) before smoothly returning to FPS.
    /// </summary>
    public class BossTouhouPhaseController : MonoBehaviour
    {
        [Header("Phase Trigger & Timing")]
        [SerializeField, Range(0.1f, 0.95f)] private float triggerHealthPercent = 0.70f;
        [Tooltip("Tempo em segundos que os padroes Touhou ficam spawnando.")]
        [SerializeField] private float phaseDuration = 15f;
        [SerializeField] private float cameraTransitionDuration = 1.25f;

        [Header("Arena & Top-Down Camera")]
        [SerializeField] private Vector3 arenaCenter = new Vector3(-1.00f, 7.70f, 0.00f);
        [SerializeField] private float arenaMinX = -15.9f;
        [SerializeField] private float arenaMaxX = 13.9f;
        [SerializeField] private float arenaMinZ = -14.9f;
        [SerializeField] private float arenaMaxZ = 14.9f;
        [SerializeField] private float topDownCameraHeight = 36.5f;
        [SerializeField] private float topDownFieldOfView = 44f;
        [SerializeField] private float touhouFogDensity = 0.004f;
        [SerializeField] private float touhouFogStartDistance = 42f;
        [SerializeField] private float touhouFogEndDistance = 110f;
        [SerializeField] private float bossMoveSpeed = 6.5f;
        [SerializeField] private float playerDodgeSpeed = 8.2f;

        [Header("Touhou Bullet-Hell Pattern")]
        [SerializeField] private float waveInterval = 0.55f;
        [SerializeField] private int bulletsPerRing = 20;
        [SerializeField] private int safeGapSlots = 3;
        [SerializeField] private float bulletSpeed = 6.8f;
        [SerializeField] private float spiralTurnRateDeg = 24f;
        [SerializeField] private float bulletDamage = 10f;
        [SerializeField] private float bulletHitRadius = 0.55f;

        [Header("References")]
        [SerializeField] private EnemyRangedAI bossAI;
        [SerializeField] private EnemyHealth bossHealth;
        [SerializeField] private GameObject protagonistModel;
        [SerializeField] private BossBulletHellPool bulletPool;
        [SerializeField] private List<Renderer> atticCeilingRenderers = new List<Renderer>();

        public bool HasTriggered { get; private set; }
        public bool IsPhaseActive { get; private set; }
        public float RemainingTime { get; private set; }
        public Camera TopDownCamera => _topDownCamera;

        private Camera _fpsCamera;
        private Camera _topDownCamera;
        private Transform _playerTransform;
        private CharacterController _playerCc;
        private PlayerHealth _playerHealth;
        private PlayerInputHandler _playerInput;
        private FirstPersonController _fpsController;
        private FirstPersonCameraLook _cameraLook;
        private PS2CameraFeel _cameraFeel;
        private PlayerWeaponInventory _weaponInventory;
        private CrosshairHUD _crosshairHud;
        private readonly List<Renderer> _hiddenWeaponRenderers = new List<Renderer>();
        private bool _canDodgeMove;
        private bool _hasSavedFog;
        private bool _savedFogEnabled;
        private float _savedFogDensity;
        private float _savedFogStart;
        private float _savedFogEnd;
        private GUIStyle _timerStyle;

        private void Awake()
        {
            ResolveReferences();
            if (protagonistModel != null) protagonistModel.SetActive(false);
        }

        private void OnEnable()
        {
            ResolveReferences();
            if (bossHealth != null) bossHealth.OnHealthChanged += HandleBossHealthChanged;
        }

        private void OnDisable()
        {
            if (bossHealth != null) bossHealth.OnHealthChanged -= HandleBossHealthChanged;
            RestoreSavedFog();
        }

        private void OnDestroy()
        {
            RestoreSavedFog();
        }

        public void Configure(
            EnemyRangedAI boss,
            GameObject protagModel,
            List<Renderer> ceilingRends)
        {
            bossAI = boss;
            bossHealth = boss != null ? boss.GetComponent<EnemyHealth>() : null;
            protagonistModel = protagModel;
            atticCeilingRenderers = ceilingRends ?? new List<Renderer>();
        }

        private void ResolveReferences()
        {
            if (bossAI == null) bossAI = GetComponentInChildren<EnemyRangedAI>(true);
            if (bossHealth == null && bossAI != null) bossHealth = bossAI.GetComponent<EnemyHealth>();
            if (bulletPool == null)
            {
                bulletPool = GetComponentInChildren<BossBulletHellPool>(true);
                if (bulletPool == null)
                {
                    var poolObj = new GameObject("BossBulletHellPool");
                    poolObj.transform.SetParent(transform, false);
                    bulletPool = poolObj.AddComponent<BossBulletHellPool>();
                }
            }

            if (_playerTransform == null)
            {
                var p = GameObject.FindWithTag("Player") ?? GameObject.Find("Player");
                if (p != null)
                {
                    _playerTransform = p.transform;
                    _playerCc = p.GetComponent<CharacterController>();
                    _playerHealth = p.GetComponent<PlayerHealth>();
                    _playerInput = p.GetComponent<PlayerInputHandler>();
                    _fpsController = p.GetComponent<FirstPersonController>();
                    _cameraLook = p.GetComponentInChildren<FirstPersonCameraLook>(true);
                    _cameraFeel = p.GetComponentInChildren<PS2CameraFeel>(true);
                    _fpsCamera = p.GetComponentInChildren<Camera>(true);
                    _weaponInventory = p.GetComponent<PlayerWeaponInventory>() ?? FindAnyObjectByType<PlayerWeaponInventory>();
                    if (protagonistModel == null)
                    {
                        Transform pm = p.transform.Find("Protagonista_Model");
                        if (pm != null) protagonistModel = pm.gameObject;
                    }
                }
            }
            if (_crosshairHud == null) _crosshairHud = FindAnyObjectByType<CrosshairHUD>(FindObjectsInactive.Include);
        }

        private void HandleBossHealthChanged(float current, float max)
        {
            if (HasTriggered || max <= 0f) return;
            if (current > 0f && (current / max) <= triggerHealthPercent)
            {
                TriggerTouhouPhase();
            }
        }

        public void TriggerTouhouPhase()
        {
            if (HasTriggered) return;
            ResolveReferences();
            if (bossAI == null || bossHealth == null || _playerTransform == null) return;
            HasTriggered = true;
            StartCoroutine(TouhouPhaseRoutine());
        }

        private void Update()
        {
            if (IsPhaseActive)
            {
                if (_weaponInventory != null)
                {
                    if (_weaponInventory.enabled) _weaponInventory.enabled = false;
                    if (_weaponInventory.CurrentWeapon is MonoBehaviour wb && wb.enabled) wb.enabled = false;
                }
            }

            if (!_canDodgeMove || _playerTransform == null) return;
            HandleTopDownDodgeMovement();
        }

        private void HandleTopDownDodgeMovement()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            float ix = 0f, iz = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) ix -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) ix += 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) iz += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) iz -= 1f;

            Vector3 move = new Vector3(ix, 0f, iz);
            if (move.sqrMagnitude > 1f) move.Normalize();

            Vector3 delta = move * (playerDodgeSpeed * Time.deltaTime);
            Vector3 nextPos = _playerTransform.position + delta;
            nextPos.x = Mathf.Clamp(nextPos.x, arenaMinX, arenaMaxX);
            nextPos.z = Mathf.Clamp(nextPos.z, arenaMinZ, arenaMaxZ);

            // Keep a minimum personal space around the Boss in the center so player never clips inside her
            Vector2 fromBoss = new Vector2(nextPos.x - arenaCenter.x, nextPos.z - arenaCenter.z);
            const float minBossDist = 1.45f;
            if (fromBoss.sqrMagnitude < minBossDist * minBossDist)
            {
                Vector2 pushed = (fromBoss.sqrMagnitude > 0.0001f ? fromBoss.normalized : Vector2.down) * minBossDist;
                nextPos.x = arenaCenter.x + pushed.x;
                nextPos.z = arenaCenter.z + pushed.y;
            }

            if (_playerCc != null) _playerCc.enabled = false;
            _playerTransform.position = nextPos;
            if (_playerCc != null) _playerCc.enabled = true;

            if (move.sqrMagnitude > 0.01f && protagonistModel != null)
            {
                Quaternion targetRot = Quaternion.LookRotation(move.normalized, Vector3.up);
                _playerTransform.rotation = Quaternion.Slerp(_playerTransform.rotation, targetRot, 14f * Time.deltaTime);
            }
        }

        private IEnumerator TouhouPhaseRoutine()
        {
            IsPhaseActive = true;
            RemainingTime = phaseDuration;

            // Capture original scene fog settings so we can fade smoothly down & restore identically
            CaptureOriginalFog();

            // 1. Boss becomes invulnerable and pauses normal shooting
            bossHealth.SetInvulnerable(true);
            bossAI.EnterEncounterIdle(_playerTransform);

            // 2. Lock FPS gameplay & weapons (no shooting allowed)
            SetFpsGameplayEnabled(false);

            // Ensure player is not standing directly on top of the center Boss spot
            Vector2 pFromCenter = new Vector2(_playerTransform.position.x - arenaCenter.x, _playerTransform.position.z - arenaCenter.z);
            if (pFromCenter.magnitude < 3.5f)
            {
                if (_playerCc != null) _playerCc.enabled = false;
                _playerTransform.position = new Vector3(arenaCenter.x, _playerTransform.position.y, arenaCenter.z - 5.5f);
                if (_playerCc != null) _playerCc.enabled = true;
            }

            // 3. Create/prep top-down camera starting seamlessly at FPS camera's exact pose!
            EnsureTopDownCamera();
            Vector3 startCamPos = _fpsCamera != null ? _fpsCamera.transform.position : _playerTransform.position + Vector3.up * 1.6f;
            Quaternion startCamRot = _fpsCamera != null ? _fpsCamera.transform.rotation : _playerTransform.rotation;
            float startFov = _fpsCamera != null ? _fpsCamera.fieldOfView : 60f;

            Vector3 topPos = arenaCenter + Vector3.up * topDownCameraHeight;
            Quaternion topRot = Quaternion.Euler(90f, 0f, 0f);

            _topDownCamera.transform.SetPositionAndRotation(startCamPos, startCamRot);
            _topDownCamera.fieldOfView = startFov;
            _topDownCamera.enabled = true;
            if (_fpsCamera != null) _fpsCamera.enabled = false;

            // 4. Simultaneously glide Boss to center AND fluidly glide Camera up to top-down view!
            Coroutine moveBossRoutine = StartCoroutine(MoveBossToCenterRoutine());
            yield return StartCoroutine(GlideCameraRoutine(startCamPos, startCamRot, startFov, topPos, topRot, topDownFieldOfView, entering: true));
            yield return moveBossRoutine;

            // 5. Bullet-hell dodging phase (duration editable in Inspector!)
            _canDodgeMove = true;
            float elapsed = 0f;
            float waveTimer = 0f;
            float spiralAngle = 0f;
            int waveIndex = 0;

            while (elapsed < phaseDuration)
            {
                if (_playerHealth != null && _playerHealth.CurrentHealth <= 0f) break;
                elapsed += Time.deltaTime;
                RemainingTime = Mathf.Max(0f, phaseDuration - elapsed);

                waveTimer -= Time.deltaTime;
                if (waveTimer <= 0f)
                {
                    waveTimer = Mathf.Max(0.12f, waveInterval);
                    SpawnTouhouWave(waveIndex, spiralAngle);
                    spiralAngle += spiralTurnRateDeg;
                    waveIndex++;
                }

                yield return null;
            }

            // 6. End Touhou phase: stop dodge movement, clear all orbs, glide camera smoothly back to FPS!
            _canDodgeMove = false;
            RemainingTime = 0f;
            bulletPool?.RecycleAll();

            // Aim player toward Boss before docking camera back into FPS eyes
            Vector3 lookBoss = arenaCenter - _playerTransform.position;
            lookBoss.y = 0f;
            if (lookBoss.sqrMagnitude > 0.001f) _playerTransform.rotation = Quaternion.LookRotation(lookBoss.normalized);
            if (_cameraLook != null) _cameraLook.SetPitch(0f);

            Vector3 dockPos = _fpsCamera != null ? _fpsCamera.transform.position : _playerTransform.position + Vector3.up * 1.6f;
            Quaternion dockRot = _fpsCamera != null ? _fpsCamera.transform.rotation : _playerTransform.rotation;
            yield return StartCoroutine(GlideCameraRoutine(topPos, topRot, topDownFieldOfView, dockPos, dockRot, startFov, entering: false));

            if (_fpsCamera != null) _fpsCamera.enabled = true;
            if (_topDownCamera != null) _topDownCamera.enabled = false;
            if (protagonistModel != null) protagonistModel.SetActive(false);
            SetCeilingVisible(true);
            SetFpsGameplayEnabled(true);

            // 7. Boss becomes vulnerable again and resumes normal FPS Boss Fight!
            bossHealth.SetInvulnerable(false);
            if (!bossHealth.IsDead && (_playerHealth == null || _playerHealth.CurrentHealth > 0f))
            {
                bossAI.StartRelentlessChase(_playerTransform);
            }

            IsPhaseActive = false;
        }

        private IEnumerator MoveBossToCenterRoutine()
        {
            var agent = bossAI.GetComponent<NavMeshAgent>();
            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.speed = bossMoveSpeed;
                agent.SetDestination(arenaCenter);
                float timeout = 3.0f;
                while (timeout > 0f && Vector2.Distance(new Vector2(bossAI.transform.position.x, bossAI.transform.position.z), new Vector2(arenaCenter.x, arenaCenter.z)) > 0.35f)
                {
                    timeout -= Time.deltaTime;
                    yield return null;
                }
                agent.isStopped = true;
                agent.ResetPath();
            }

            // Smooth final snap to exact center
            Vector3 start = bossAI.transform.position;
            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.deltaTime;
                bossAI.transform.position = Vector3.Lerp(start, arenaCenter, t / 0.25f);
                yield return null;
            }
            bossAI.transform.position = arenaCenter;
        }

        private IEnumerator GlideCameraRoutine(
            Vector3 fromPos, Quaternion fromRot, float fromFov,
            Vector3 toPos, Quaternion toRot, float toFov,
            bool entering)
        {
            float dur = Mathf.Max(0.2f, cameraTransitionDuration);
            float elapsed = 0f;
            bool ceilingSwitched = false;
            bool modelSwitched = false;

            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float ease = u * u * (3f - 2f * u); // SmoothStep

                _topDownCamera.transform.position = Vector3.Lerp(fromPos, toPos, ease);
                _topDownCamera.transform.rotation = Quaternion.Slerp(fromRot, toRot, ease);
                _topDownCamera.fieldOfView = Mathf.Lerp(fromFov, toFov, ease);
                ApplyBlendedFog(entering ? ease : (1f - ease));

                if (entering)
                {
                    if (!modelSwitched && u >= 0.18f) { modelSwitched = true; if (protagonistModel != null) protagonistModel.SetActive(true); }
                    if (!ceilingSwitched && u >= 0.22f) { ceilingSwitched = true; SetCeilingVisible(false); }
                }
                else
                {
                    if (!ceilingSwitched && u >= 0.72f) { ceilingSwitched = true; SetCeilingVisible(true); }
                    if (!modelSwitched && u >= 0.82f) { modelSwitched = true; if (protagonistModel != null) protagonistModel.SetActive(false); }
                }

                yield return null;
            }

            _topDownCamera.transform.SetPositionAndRotation(toPos, toRot);
            _topDownCamera.fieldOfView = toFov;
            if (entering)
            {
                if (protagonistModel != null) protagonistModel.SetActive(true);
                SetCeilingVisible(false);
                ApplyBlendedFog(1f);
            }
            else
            {
                SetCeilingVisible(true);
                if (protagonistModel != null) protagonistModel.SetActive(false);
                RestoreSavedFog();
            }
        }

        private void CaptureOriginalFog()
        {
            if (_hasSavedFog) return;
            _hasSavedFog = true;
            _savedFogEnabled = RenderSettings.fog;
            _savedFogDensity = RenderSettings.fogDensity;
            _savedFogStart = RenderSettings.fogStartDistance;
            _savedFogEnd = RenderSettings.fogEndDistance;
        }

        private void ApplyBlendedFog(float touhouWeight)
        {
            if (!_hasSavedFog) return;
            float t = Mathf.Clamp01(touhouWeight);
            RenderSettings.fog = _savedFogEnabled;
            RenderSettings.fogDensity = Mathf.Lerp(_savedFogDensity, touhouFogDensity, t);
            RenderSettings.fogStartDistance = Mathf.Lerp(_savedFogStart, touhouFogStartDistance, t);
            RenderSettings.fogEndDistance = Mathf.Lerp(_savedFogEnd, touhouFogEndDistance, t);
        }

        private void RestoreSavedFog()
        {
            if (!_hasSavedFog) return;
            RenderSettings.fog = _savedFogEnabled;
            RenderSettings.fogDensity = _savedFogDensity;
            RenderSettings.fogStartDistance = _savedFogStart;
            RenderSettings.fogEndDistance = _savedFogEnd;
            _hasSavedFog = false;
        }

        private void SpawnTouhouWave(int waveIndex, float baseAngleDeg)
        {
            if (bulletPool == null) return;

            Vector3 origin = new Vector3(arenaCenter.x, arenaCenter.y + 0.95f, arenaCenter.z);
            int count = Mathf.Max(8, bulletsPerRing);
            float step = 360f / count;
            int gapStartA = (waveIndex * 3) % count;
            int gapStartB = (gapStartA + count / 2) % count;

            // Pattern 1: Expanding Touhou ring with 2 rotating safe corridors (inspired by Maze of Love!)
            for (int i = 0; i < count; i++)
            {
                if (IsInsideGap(i, gapStartA, safeGapSlots, count) || IsInsideGap(i, gapStartB, safeGapSlots, count))
                    continue;

                float rad = (baseAngleDeg + i * step) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                bulletPool.SpawnOrb(origin, dir, bulletSpeed, bulletDamage, bulletHitRadius,
                    _playerTransform, _playerHealth, arenaMinX - 1f, arenaMaxX + 1f, arenaMinZ - 1f, arenaMaxZ + 1f);
            }

            // Pattern 2: Counter-rotating fast inner spiral arms every other wave
            if (waveIndex % 2 == 1)
            {
                const int arms = 4;
                for (int a = 0; a < arms; a++)
                {
                    float rad = (-baseAngleDeg * 1.4f + a * (360f / arms)) * Mathf.Deg2Rad;
                    Vector3 dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                    bulletPool.SpawnOrb(origin, dir, bulletSpeed * 1.25f, bulletDamage, bulletHitRadius,
                        _playerTransform, _playerHealth, arenaMinX - 1f, arenaMaxX + 1f, arenaMinZ - 1f, arenaMaxZ + 1f);
                }
            }
        }

        private static bool IsInsideGap(int idx, int gapStart, int gapWidth, int total)
        {
            int diff = (idx - gapStart + total) % total;
            return diff < gapWidth;
        }

        private void EnsureTopDownCamera()
        {
            if (_topDownCamera != null) return;
            var camObj = new GameObject("TopDownBossCamera");
            camObj.transform.SetParent(transform, false);
            _topDownCamera = camObj.AddComponent<Camera>();
            _topDownCamera.nearClipPlane = 0.2f;
            _topDownCamera.farClipPlane = 90f;
            _topDownCamera.clearFlags = CameraClearFlags.SolidColor;
            _topDownCamera.backgroundColor = new Color(0.03f, 0.02f, 0.04f, 1f);
            _topDownCamera.depth = 5f;
            _topDownCamera.enabled = false;
        }

        private void SetCeilingVisible(bool visible)
        {
            for (int i = 0; i < atticCeilingRenderers.Count; i++)
            {
                if (atticCeilingRenderers[i] != null) atticCeilingRenderers[i].enabled = visible;
            }
        }

        private void SetFpsGameplayEnabled(bool enabled)
        {
            if (_playerInput != null) { _playerInput.ClearBufferedInputs(); _playerInput.enabled = enabled; }
            if (_fpsController != null) _fpsController.enabled = enabled;
            if (_cameraLook != null) _cameraLook.enabled = enabled;
            if (_cameraFeel != null) _cameraFeel.enabled = enabled;
            if (_weaponInventory != null)
            {
                if (_weaponInventory.CurrentWeapon is MonoBehaviour wb) wb.enabled = enabled;
                _weaponInventory.enabled = enabled;
            }
            if (_crosshairHud != null) _crosshairHud.gameObject.SetActive(enabled);

            if (!enabled)
            {
                _hiddenWeaponRenderers.Clear();
                if (_fpsCamera != null)
                {
                    foreach (var r in _fpsCamera.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r != null && r.enabled) { r.enabled = false; _hiddenWeaponRenderers.Add(r); }
                    }
                }
            }
            else
            {
                for (int i = 0; i < _hiddenWeaponRenderers.Count; i++)
                    if (_hiddenWeaponRenderers[i] != null) _hiddenWeaponRenderers[i].enabled = true;
                _hiddenWeaponRenderers.Clear();
            }
        }

        private void OnGUI()
        {
            if (!IsPhaseActive || !_canDodgeMove) return;
            if (_timerStyle == null)
            {
                _timerStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 28,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.UpperCenter
                };
                _timerStyle.normal.textColor = new Color(1f, 0.92f, 0.72f, 1f);
            }
            GUI.Label(new Rect(0f, 22f, Screen.width, 48f), $"DESVIE! {RemainingTime:F1}s", _timerStyle);
        }
    }
}
