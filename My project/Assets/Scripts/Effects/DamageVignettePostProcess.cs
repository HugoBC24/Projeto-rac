using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ProjectRac.Player;

namespace ProjectRac.Effects
{
    public class DamageVignettePostProcess : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerHealth playerHealth;

        [Header("Damage Vignette Settings")]
        [Range(0f, 1f)] [SerializeField] private float minDamageVignetteIntensity = 0.20f;
        [Range(0f, 1f)] [SerializeField] private float maxDamageVignetteIntensity = 0.68f;
        [SerializeField] private float holdDuration = 5.0f;
        [SerializeField] private float fadeOutDuration = 2.0f;
        [Range(0.01f, 1f)] [SerializeField] private float vignetteSmoothness = 0.42f;
        [SerializeField] private Color vignetteColor = new Color(0.32f, 0.02f, 0.02f, 1f);

        public float CurrentIntensity => _vignette != null ? _vignette.intensity.value : 0f;
        public float RemainingHoldTime => _holdTimer;

        private Volume _volume;
        private VolumeProfile _runtimeProfile;
        private Vignette _vignette;
        private float _holdTimer;
        private float _peakIntensity;
        private float _currentIntensity;
        private bool _active;

        private void Awake()
        {
            ResolveReferences();
            SetupVolume();
        }

        private void OnEnable()
        {
            ResolveReferences();
            if (playerHealth != null)
            {
                playerHealth.OnPlayerDamaged += HandlePlayerDamaged;
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnPlayerDamaged -= HandlePlayerDamaged;
            }
        }

        private void OnDestroy()
        {
            if (_runtimeProfile != null) Destroy(_runtimeProfile);
        }

        private void ResolveReferences()
        {
            if (playerHealth == null)
            {
                playerHealth = GetComponentInParent<PlayerHealth>();
                if (playerHealth == null) playerHealth = FindAnyObjectByType<PlayerHealth>();
            }
        }

        private void SetupVolume()
        {
            if (!TryGetComponent<Volume>(out _volume))
            {
                _volume = gameObject.AddComponent<Volume>();
            }

            _volume.isGlobal = true;
            _volume.priority = 30f;

            _runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            _runtimeProfile.name = "DamageVignetteProfile";

            _vignette = _runtimeProfile.Add<Vignette>(true);
            _vignette.intensity.overrideState = true;
            _vignette.intensity.value = 0f;
            _vignette.smoothness.overrideState = true;
            _vignette.smoothness.value = vignetteSmoothness;
            _vignette.color.overrideState = true;
            _vignette.color.value = vignetteColor;

            _volume.profile = _runtimeProfile;
            _volume.weight = 1f;
            _volume.enabled = false;
        }

        public void TriggerDamageVignette()
        {
            _peakIntensity = ComputeHealthScaledIntensity();
            _currentIntensity = _peakIntensity;
            _holdTimer = holdDuration;
            _active = true;

            if (_vignette != null)
            {
                _vignette.intensity.value = _currentIntensity;
                _vignette.color.value = vignetteColor;
                _vignette.smoothness.value = vignetteSmoothness;
            }

            if (_volume != null)
            {
                _volume.weight = 1f;
                _volume.enabled = true;
            }
        }

        private float ComputeHealthScaledIntensity()
        {
            ResolveReferences();
            float missingRatio = 0.5f;
            if (playerHealth != null && playerHealth.MaxHealth > 0f)
            {
                missingRatio = 1f - Mathf.Clamp01(playerHealth.CurrentHealth / playerHealth.MaxHealth);
            }
            return Mathf.Lerp(minDamageVignetteIntensity, maxDamageVignetteIntensity, missingRatio);
        }

        private void HandlePlayerDamaged()
        {
            TriggerDamageVignette();
        }

        private void Update()
        {
            if (!_active || _volume == null || _vignette == null) return;

            if (_holdTimer > 0f)
            {
                _holdTimer -= Time.deltaTime;
                _vignette.intensity.value = _peakIntensity;
                return;
            }

            float fadeSpeed = fadeOutDuration > 0.01f ? (_peakIntensity / fadeOutDuration) : _peakIntensity;
            _currentIntensity = Mathf.MoveTowards(_currentIntensity, 0f, fadeSpeed * Time.deltaTime);
            _vignette.intensity.value = _currentIntensity;

            if (_currentIntensity <= 0.001f)
            {
                _currentIntensity = 0f;
                _vignette.intensity.value = 0f;
                _volume.enabled = false;
                _active = false;
            }
        }
    }
}
