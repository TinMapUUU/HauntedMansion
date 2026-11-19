using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HauntedMansion.Effects
{
    /// <summary>
    /// Simulates natural flickering flame for dungeon torches and sconces (e.g. in Crypt).
    /// </summary>
    [RequireComponent(typeof(Light2D))]
    public class TorchFlicker2D : MonoBehaviour
    {
        [Header("Intensity Variation")]
        [SerializeField] private float baseIntensity = 1.0f;
        [SerializeField] private float flickerRange = 0.25f;
        [SerializeField] private float flickerSpeed = 8.0f;

        [Header("Position Jitter (Subtle flame dance)")]
        [SerializeField] private bool enablePositionJitter = true;
        [SerializeField] private float jitterDistance = 0.03f;

        private Light2D torchLight;
        private Vector3 initialPosition;
        private float noiseSeed;

        private void Awake()
        {
            torchLight = GetComponent<Light2D>();
            initialPosition = transform.localPosition;
            noiseSeed = Random.Range(0f, 100f);
        }

        private void Update()
        {
            if (torchLight == null) return;

            // Smooth natural flame flicker via Perlin noise
            float time = Time.time * flickerSpeed;
            float noise = Mathf.PerlinNoise(noiseSeed, time) - 0.5f;
            torchLight.intensity = Mathf.Max(0.1f, baseIntensity + noise * 2f * flickerRange);

            if (enablePositionJitter)
            {
                float jitterX = (Mathf.PerlinNoise(noiseSeed + 10f, time * 0.7f) - 0.5f) * jitterDistance;
                float jitterY = (Mathf.PerlinNoise(noiseSeed + 20f, time * 0.7f) - 0.5f) * jitterDistance;
                transform.localPosition = initialPosition + new Vector3(jitterX, jitterY, 0f);
            }
        }

        public void Configure(float baseInt, float range, float speed, Color color)
        {
            baseIntensity = baseInt;
            flickerRange = range;
            flickerSpeed = speed;
            initialPosition = transform.localPosition;
            if (torchLight == null) torchLight = GetComponent<Light2D>();
            if (torchLight != null)
            {
                torchLight.color = color;
                torchLight.intensity = baseIntensity;
            }
        }
    }
}
