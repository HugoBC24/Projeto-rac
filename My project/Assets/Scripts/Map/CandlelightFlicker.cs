using UnityEngine;

namespace ProjectRac.Map
{
    /// <summary>
    /// Organic warm candlelight flicker for ceiling chandeliers and wall sconces.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class CandlelightFlicker : MonoBehaviour
    {
        [SerializeField] private float baseIntensity = 4.2f;
        [SerializeField] private float flickerAmplitude = 0.45f;
        [SerializeField] private float flickerSpeed = 5.5f;
        [SerializeField] private Transform flameVisual;
        [SerializeField] private float flameScaleJitter = 0.08f;

        private Light _light;
        private float _seed;
        private Vector3 _baseFlameScale = Vector3.one;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _seed = Random.Range(0f, 100f);

            if (_light != null && baseIntensity <= 0f)
            {
                baseIntensity = _light.intensity;
            }

            if (flameVisual != null)
            {
                _baseFlameScale = flameVisual.localScale;
            }
        }

        public void Configure(float intensity, float amplitude, float speed, Transform flame = null)
        {
            baseIntensity = intensity;
            flickerAmplitude = amplitude;
            flickerSpeed = speed;
            flameVisual = flame;

            if (flameVisual != null)
            {
                _baseFlameScale = flameVisual.localScale;
            }
        }

        private void Update()
        {
            if (_light == null) return;

            float noise = Mathf.PerlinNoise(_seed, Time.time * flickerSpeed);
            float centered = (noise - 0.5f) * 2f;
            _light.intensity = Mathf.Max(0.2f, baseIntensity + centered * flickerAmplitude);

            if (flameVisual != null)
            {
                float scaleFactor = 1f + centered * flameScaleJitter;
                flameVisual.localScale = new Vector3(
                    _baseFlameScale.x * (1f - centered * flameScaleJitter * 0.4f),
                    _baseFlameScale.y * scaleFactor,
                    _baseFlameScale.z * (1f - centered * flameScaleJitter * 0.4f));
            }
        }
    }
}
