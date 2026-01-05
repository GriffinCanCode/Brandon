using UnityEngine;

namespace Brandon.Lighting
{
    /// <summary>
    /// Creates eerie flickering light effects with multiple modes.
    /// Attach to any Light component for horror atmosphere.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class FlickerLight : MonoBehaviour
    {
        public enum FlickerMode { None, Candle, Fluorescent, Electrical, Dying, Pulse, Random }

        [Header("Flicker Settings")]
        [SerializeField] private FlickerMode mode = FlickerMode.Candle;
        [SerializeField, Range(0f, 1f)] private float flickerIntensity = 0.3f;
        [SerializeField, Range(0.1f, 20f)] private float flickerSpeed = 5f;
        [SerializeField] private bool syncWithFear = true;

        [Header("Color Shift")]
        [SerializeField] private bool enableColorShift = true;
        [SerializeField] private Color baseColor = new(0.6f, 0.7f, 0.9f);
        [SerializeField] private Color flickerColor = new(0.5f, 0.55f, 0.75f);

        [Header("Advanced")]
        [SerializeField] private AnimationCurve customFlickerCurve;
        [SerializeField, Range(0f, 1f)] private float offChance = 0.02f;
        [SerializeField] private float offDuration = 0.1f;

        private Light targetLight;
        private float baseIntensity;
        private float flickerTimer;
        private float offTimer;
        private bool isOff;
        private bool forcedOff;
        private bool wasEnabled;

        // Precomputed noise seeds for each light
        private float noiseSeedX;
        private float noiseSeedY;

        void Awake()
        {
            targetLight = GetComponent<Light>();
            baseIntensity = targetLight.intensity;
            baseColor = targetLight.color;
            wasEnabled = targetLight.enabled;
            
            // Unique seeds per light instance
            noiseSeedX = Random.Range(0f, 1000f);
            noiseSeedY = Random.Range(0f, 1000f);
            
            InitializeCustomCurve();
        }

        void InitializeCustomCurve()
        {
            if (customFlickerCurve != null && customFlickerCurve.length > 0) return;
            
            customFlickerCurve = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.1f, 0.6f),
                new Keyframe(0.15f, 0.9f),
                new Keyframe(0.2f, 0.3f),
                new Keyframe(0.35f, 1f),
                new Keyframe(0.5f, 0.7f),
                new Keyframe(0.6f, 0.2f),
                new Keyframe(0.65f, 0.8f),
                new Keyframe(0.8f, 1f),
                new Keyframe(0.9f, 0.5f),
                new Keyframe(1f, 1f)
            );
        }

        void Update()
        {
            if (forcedOff || !targetLight) return;
            
            flickerTimer += Time.deltaTime * flickerSpeed;

            // Handle random off moments
            if (HandleOffState()) return;

            float intensity = CalculateFlickerIntensity();
            
            // Amplify flicker during fear
            if (syncWithFear && HorrorLightingManager.Instance != null)
            {
                float fearMod = 1f + HorrorLightingManager.Instance.GetGlobalBrightness() * 0.5f;
                intensity *= fearMod;
            }

            targetLight.intensity = baseIntensity * intensity;

            if (enableColorShift) ApplyColorShift(intensity);
        }

        bool HandleOffState()
        {
            if (isOff)
            {
                offTimer -= Time.deltaTime;
                if (offTimer <= 0f)
                {
                    isOff = false;
                    targetLight.enabled = true;
                }
                return true;
            }

            if (Random.value < offChance * Time.deltaTime * flickerSpeed)
            {
                isOff = true;
                offTimer = offDuration * Random.Range(0.5f, 1.5f);
                targetLight.enabled = false;
                return true;
            }

            return false;
        }

        float CalculateFlickerIntensity() => mode switch
        {
            FlickerMode.None => 1f,
            FlickerMode.Candle => CalculateCandleFlicker(),
            FlickerMode.Fluorescent => CalculateFluorescentFlicker(),
            FlickerMode.Electrical => CalculateElectricalFlicker(),
            FlickerMode.Dying => CalculateDyingFlicker(),
            FlickerMode.Pulse => CalculatePulseFlicker(),
            FlickerMode.Random => CalculateRandomFlicker(),
            _ => 1f
        };

        float CalculateCandleFlicker()
        {
            // Organic, smooth flickering like a candle
            float noise1 = Mathf.PerlinNoise(flickerTimer + noiseSeedX, noiseSeedY);
            float noise2 = Mathf.PerlinNoise(flickerTimer * 2f + noiseSeedY, noiseSeedX);
            float combined = (noise1 * 0.7f + noise2 * 0.3f);
            return Mathf.Lerp(1f - flickerIntensity, 1f, combined);
        }

        float CalculateFluorescentFlicker()
        {
            // Harsh, occasional flicker like failing fluorescent
            float base_intensity = 1f;
            float glitch = Mathf.PerlinNoise(flickerTimer * 3f + noiseSeedX, 0f);
            
            if (glitch > 0.85f)
            {
                float rapid = Mathf.Sin(flickerTimer * 50f);
                base_intensity = rapid > 0 ? 1f : 0.2f;
            }
            
            return base_intensity * Mathf.Lerp(1f - flickerIntensity * 0.3f, 1f, 
                Mathf.PerlinNoise(flickerTimer * 0.5f + noiseSeedY, 0f));
        }

        float CalculateElectricalFlicker()
        {
            // Erratic, electrical interference style
            float noise = Mathf.PerlinNoise(flickerTimer * 4f + noiseSeedX, noiseSeedY);
            float spike = Mathf.Pow(noise, 3f);
            
            if (Random.value < 0.02f) return Random.Range(0.1f, 0.3f);
            if (Random.value < 0.05f) return Random.Range(1.2f, 1.5f);
            
            return Mathf.Lerp(1f - flickerIntensity, 1f + flickerIntensity * 0.2f, spike);
        }

        float CalculateDyingFlicker()
        {
            // Light struggling to stay on
            float curvePos = (flickerTimer % 1f);
            float curveVal = customFlickerCurve.Evaluate(curvePos);
            
            float struggle = Mathf.PerlinNoise(flickerTimer * 2f + noiseSeedX, 0f);
            if (struggle > 0.9f) curveVal *= 0.1f;
            
            return curveVal * Mathf.Lerp(0.3f, 1f, 1f - flickerIntensity);
        }

        float CalculatePulseFlicker()
        {
            // Rhythmic pulsing
            float pulse = (Mathf.Sin(flickerTimer * Mathf.PI * 2f) + 1f) * 0.5f;
            return Mathf.Lerp(1f - flickerIntensity, 1f, pulse);
        }

        float CalculateRandomFlicker()
        {
            // Pure randomness with noise smoothing
            float noise = Mathf.PerlinNoise(flickerTimer * 10f + noiseSeedX, noiseSeedY * 0.5f);
            float random = Random.value;
            float combined = Mathf.Lerp(noise, random, 0.3f);
            return Mathf.Lerp(1f - flickerIntensity, 1f + flickerIntensity * 0.1f, combined);
        }

        void ApplyColorShift(float intensity)
        {
            float colorLerp = 1f - intensity;
            targetLight.color = Color.Lerp(baseColor, flickerColor, colorLerp * flickerIntensity);
        }

        #region Public API

        public void ForceOff()
        {
            forcedOff = true;
            wasEnabled = targetLight.enabled;
            targetLight.enabled = false;
        }

        public void RestoreState()
        {
            forcedOff = false;
            targetLight.enabled = wasEnabled;
        }

        public void SetMode(FlickerMode newMode) => mode = newMode;
        public void SetIntensity(float intensity) => flickerIntensity = Mathf.Clamp01(intensity);
        public void SetBaseIntensity(float intensity) => baseIntensity = intensity;

        /// <summary>Trigger a dramatic flicker burst</summary>
        public void TriggerBurst(float duration = 0.5f) => StartCoroutine(BurstSequence(duration));

        System.Collections.IEnumerator BurstSequence(float duration)
        {
            var originalMode = mode;
            mode = FlickerMode.Electrical;
            flickerIntensity = 0.8f;
            
            yield return new WaitForSeconds(duration);
            
            mode = originalMode;
            flickerIntensity = 0.3f;
        }

        #endregion
    }
}
