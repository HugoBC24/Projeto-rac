using UnityEngine;

namespace ProjectRac.Player
{
    /// <summary>
    /// Continuous collapse tremor + periodic heavy rumble pulses applied to the FirstPersonCamera
    /// during the final mansion escape sequence.
    /// </summary>
    public class CollapseCameraShake : MonoBehaviour
    {
        [SerializeField] private float basePosAmplitude = 0.045f;
        [SerializeField] private float baseRotAmplitude = 0.95f;
        [SerializeField] private float shakeFrequency = 18f;
        [SerializeField] private float pulseInterval = 3.2f;
        [SerializeField] private float pulseMultiplier = 2.4f;
        [SerializeField] private float pulseDuration = 0.65f;

        public bool IsShaking => _isShaking;

        private bool _isShaking;
        private float _pulseTimer;
        private float _pulseRemaining;
        private Vector3 _lastPosOffset;
        private Vector3 _lastRotOffset;

        public void StartCollapseShake()
        {
            _isShaking = true;
            _pulseTimer = 0.8f;
            _pulseRemaining = pulseDuration;
        }

        public void StopCollapseShake()
        {
            if (!_isShaking) return;
            _isShaking = false;
            RemovePreviousOffset();
        }

        private void OnDisable() => RemovePreviousOffset();

        private void LateUpdate()
        {
            if (!_isShaking) return;

            RemovePreviousOffset();

            _pulseTimer -= Time.deltaTime;
            if (_pulseTimer <= 0f)
            {
                _pulseTimer = pulseInterval;
                _pulseRemaining = pulseDuration;
            }

            float mult = 1f;
            if (_pulseRemaining > 0f)
            {
                _pulseRemaining -= Time.deltaTime;
                mult = Mathf.Lerp(1f, pulseMultiplier, Mathf.Clamp01(_pulseRemaining / Mathf.Max(0.05f, pulseDuration)));
            }

            float t = Time.time * shakeFrequency;
            float nx = (Mathf.PerlinNoise(t, 1.7f) - 0.5f) * 2f;
            float ny = (Mathf.PerlinNoise(4.3f, t) - 0.5f) * 2f;
            float nz = (Mathf.PerlinNoise(t * 0.8f, 9.1f) - 0.5f) * 2f;

            _lastPosOffset = new Vector3(nx, ny, 0f) * (basePosAmplitude * mult);
            _lastRotOffset = new Vector3(ny * 0.5f, nx * 0.4f, nz) * (baseRotAmplitude * mult);

            transform.localPosition += _lastPosOffset;
            transform.localEulerAngles += _lastRotOffset;
        }

        private void RemovePreviousOffset()
        {
            if (_lastPosOffset.sqrMagnitude > 0f)
            {
                transform.localPosition -= _lastPosOffset;
                _lastPosOffset = Vector3.zero;
            }
            if (_lastRotOffset.sqrMagnitude > 0f)
            {
                transform.localEulerAngles -= _lastRotOffset;
                _lastRotOffset = Vector3.zero;
            }
        }
    }
}
