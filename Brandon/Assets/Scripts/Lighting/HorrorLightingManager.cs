using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using Brandon.Effects;
using Brandon.Enemy;

namespace Brandon.Lighting
{
    /// <summary>
    /// Master lighting controller for horror atmosphere.
    /// Manages global illumination, light zones, and dynamic fear-based lighting.
    /// Uses light as a motif - safety in brightness, terror in darkness.
    /// </summary>
    public class HorrorLightingManager : MonoBehaviour
    {
        public static HorrorLightingManager Instance { get; private set; }

        [Header("Global Lighting")]
        [SerializeField] private Light moonlight;
        [SerializeField] private Color ambientDark = new(0.06f, 0.07f, 0.12f);
        [SerializeField] private Color ambientSafe = new(0.15f, 0.16f, 0.22f);
        [SerializeField] private Color ambientPanic = new(0.05f, 0.02f, 0.03f);
        [SerializeField, Range(0f, 2f)] private float globalBrightness = 1f;

        [Header("Moonlight Settings")]
        [SerializeField] private Color moonlightColor = new(0.6f, 0.65f, 0.85f);
        [SerializeField] private Color moonlightFear = new(0.35f, 0.3f, 0.5f);
        [SerializeField, Range(0f, 3f)] private float moonlightIntensity = 1.2f;
        [SerializeField] private bool moonlightFlicker = true;
        [SerializeField] private float flickerIntensity = 0.08f;

        [Header("Player Light")]
        [SerializeField] private Light flashlight;
        [SerializeField] private Color flashlightColor = new(1f, 0.95f, 0.85f);
        [SerializeField, Range(0f, 3f)] private float flashlightRange = 15f;
        [SerializeField, Range(0f, 90f)] private float flashlightAngle = 45f;
        [SerializeField] private float flashlightBatteryDrain = 0.5f;
        [SerializeField] private AnimationCurve batteryFlickerCurve;

        [Header("Fear Response")]
        [SerializeField] private bool fearAffectsLighting = true;
        [SerializeField] private float fearLightDimFactor = 0.6f;
        [SerializeField] private float fearColorShift = 0.3f;
        [SerializeField] private float lightResponseSpeed = 2f;

        [Header("Light Zones")]
        [SerializeField] private List<LightZone> lightZones = new();
        [SerializeField] private float zoneBlendDistance = 3f;

        [Header("Volumetric Settings")]
        [SerializeField] private bool enableVolumetrics = true;
        [SerializeField, Range(0f, 0.1f)] private float volumetricDensity = 0.015f;
        [SerializeField] private Color volumetricColor = new(0.03f, 0.035f, 0.06f, 1f);

        // Runtime state
        private float currentFearLevel;
        private float targetBrightness;
        private Color currentAmbient;
        private Color targetAmbient;
        private float currentMoonIntensity;
        private float flashlightBattery = 1f;
        private bool flashlightOn = true;
        private LightZone currentZone;
        private float zoneBlendFactor;

        // Cached references
        private HorrorEffects horrorEffects;
        private BrandonAI brandon;
        private Transform playerTransform;
        private List<FlickerLight> flickerLights = new();

        // Events
        public event System.Action<LightZone> OnZoneEntered;
        public event System.Action<float> OnBatteryChanged;
        public event System.Action OnFlashlightDied;

        void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            CacheReferences();
            InitializeLighting();
            InitializeBatteryCurve();
            FindAllFlickerLights();
        }

        void CacheReferences()
        {
            horrorEffects = FindFirstObjectByType<HorrorEffects>();
            brandon = FindFirstObjectByType<BrandonAI>();
            playerTransform = GameObject.FindGameObjectWithTag("Player")?.transform;
            moonlight ??= FindDirectionalLight();
        }

        Light FindDirectionalLight()
        {
            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional) return light;
            return null;
        }

        void InitializeLighting()
        {
            // Set render settings for nuanced horror atmosphere
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.08f, 0.1f, 0.18f);
            RenderSettings.ambientEquatorColor = new Color(0.04f, 0.05f, 0.08f);
            RenderSettings.ambientGroundColor = new Color(0.02f, 0.02f, 0.03f);
            RenderSettings.ambientIntensity = 1f;
            
            // Enhanced fog for depth
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.02f, 0.025f, 0.04f);
            RenderSettings.fogDensity = 0.012f;
            
            currentAmbient = ambientDark;
            targetAmbient = ambientDark;

            // Configure moonlight with stronger presence
            if (moonlight)
            {
                moonlight.color = moonlightColor;
                moonlight.intensity = moonlightIntensity;
                moonlight.shadows = LightShadows.Soft;
                moonlight.shadowStrength = 0.85f;
                currentMoonIntensity = moonlightIntensity;
            }

            // Configure flashlight
            if (flashlight)
            {
                flashlight.type = LightType.Spot;
                flashlight.color = flashlightColor;
                flashlight.range = flashlightRange;
                flashlight.spotAngle = flashlightAngle;
                flashlight.innerSpotAngle = flashlightAngle * 0.6f;
                flashlight.shadows = LightShadows.Soft;
                flashlight.intensity = 2f;
            }

            targetBrightness = globalBrightness;
        }

        void InitializeBatteryCurve()
        {
            if (batteryFlickerCurve == null || batteryFlickerCurve.length == 0)
            {
                batteryFlickerCurve = new AnimationCurve(
                    new Keyframe(0f, 1f),
                    new Keyframe(0.15f, 0.3f),
                    new Keyframe(0.3f, 0.9f),
                    new Keyframe(0.5f, 0.1f),
                    new Keyframe(0.7f, 0.8f),
                    new Keyframe(1f, 0f)
                );
            }
        }

        void FindAllFlickerLights() => flickerLights.AddRange(FindObjectsByType<FlickerLight>(FindObjectsSortMode.None));

        void Update()
        {
            UpdateFearLevel();
            UpdateGlobalLighting();
            UpdateMoonlight();
            UpdateFlashlight();
            UpdateLightZones();
            UpdateVolumetrics();
        }

        #region Fear-Based Lighting

        void UpdateFearLevel()
        {
            float targetFear = horrorEffects ? horrorEffects.FearLevel : 0f;
            currentFearLevel = Mathf.Lerp(currentFearLevel, targetFear, Time.deltaTime * lightResponseSpeed);
        }

        void UpdateGlobalLighting()
        {
            if (!fearAffectsLighting) return;

            // Determine target ambient based on fear and zone
            Color baseAmbient = currentZone ? currentZone.ambientColor : ambientDark;
            Color safeAmbient = currentZone?.isSafeZone == true ? ambientSafe : baseAmbient;
            targetAmbient = Color.Lerp(safeAmbient, ambientPanic, currentFearLevel * fearColorShift);

            // Smooth ambient transition
            currentAmbient = Color.Lerp(currentAmbient, targetAmbient, Time.deltaTime * lightResponseSpeed);
            
            // Apply nuanced trilight ambient
            float zoneBoost = currentZone?.brightnessModifier ?? 1f;
            Color skyColor = new Color(
                Mathf.Lerp(0.08f, 0.15f, zoneBoost - 0.5f),
                Mathf.Lerp(0.1f, 0.18f, zoneBoost - 0.5f),
                Mathf.Lerp(0.18f, 0.28f, zoneBoost - 0.5f)
            );
            skyColor = Color.Lerp(skyColor, ambientPanic * 0.5f, currentFearLevel * 0.4f);
            
            RenderSettings.ambientSkyColor = skyColor * globalBrightness;
            RenderSettings.ambientEquatorColor = currentAmbient * globalBrightness * 0.6f;
            RenderSettings.ambientGroundColor = currentAmbient * globalBrightness * 0.3f;

            // Dim overall lighting during fear
            float fearDim = Mathf.Lerp(1f, fearLightDimFactor, currentFearLevel);
            RenderSettings.ambientIntensity = fearDim;
        }

        void UpdateMoonlight()
        {
            if (!moonlight) return;

            // Fear affects moonlight
            Color targetColor = Color.Lerp(moonlightColor, moonlightFear, currentFearLevel);
            moonlight.color = Color.Lerp(moonlight.color, targetColor, Time.deltaTime * lightResponseSpeed);

            // Calculate target intensity
            float targetIntensity = moonlightIntensity * Mathf.Lerp(1f, fearLightDimFactor, currentFearLevel);

            // Apply subtle flicker
            if (moonlightFlicker)
            {
                float flicker = Mathf.PerlinNoise(Time.time * 2f, 0f) * flickerIntensity;
                targetIntensity += flicker - flickerIntensity * 0.5f;
            }

            currentMoonIntensity = Mathf.Lerp(currentMoonIntensity, targetIntensity, Time.deltaTime * lightResponseSpeed);
            moonlight.intensity = currentMoonIntensity;
        }

        #endregion

        #region Flashlight System

        void UpdateFlashlight()
        {
            if (!flashlight) return;

            // Toggle flashlight
            if (Input.GetKeyDown(KeyCode.F)) ToggleFlashlight();

            if (!flashlightOn || flashlightBattery <= 0f)
            {
                flashlight.enabled = false;
                return;
            }

            flashlight.enabled = true;

            // Drain battery
            flashlightBattery = Mathf.Max(0f, flashlightBattery - flashlightBatteryDrain * Time.deltaTime * 0.01f);
            OnBatteryChanged?.Invoke(flashlightBattery);

            // Flicker at low battery
            float intensity = 1f;
            if (flashlightBattery < 0.3f)
            {
                float flickerTime = (Time.time * 10f) % 1f;
                float flickerStrength = 1f - flashlightBattery / 0.3f;
                intensity = Mathf.Lerp(1f, batteryFlickerCurve.Evaluate(flickerTime), flickerStrength);
            }

            // Fear dims flashlight
            intensity *= Mathf.Lerp(1f, 0.7f, currentFearLevel);
            flashlight.intensity = intensity;

            // Flashlight death
            if (flashlightBattery <= 0f)
            {
                OnFlashlightDied?.Invoke();
                StartCoroutine(FlashlightDeathSequence());
            }
        }

        System.Collections.IEnumerator FlashlightDeathSequence()
        {
            for (int i = 0; i < 3; i++)
            {
                flashlight.enabled = true;
                flashlight.intensity = 0.3f;
                yield return new WaitForSeconds(0.1f);
                flashlight.enabled = false;
                yield return new WaitForSeconds(0.15f);
            }
            flashlight.enabled = false;
        }

        public void ToggleFlashlight() => flashlightOn = !flashlightOn && flashlightBattery > 0f;
        public void RechargeBattery(float amount)
        {
            flashlightBattery = Mathf.Min(1f, flashlightBattery + amount);
            OnBatteryChanged?.Invoke(flashlightBattery);
        }

        #endregion

        #region Light Zones

        void UpdateLightZones()
        {
            if (!playerTransform || lightZones.Count == 0) return;

            LightZone closestZone = null;
            float closestDist = float.MaxValue;

            foreach (var zone in lightZones)
            {
                if (!zone || !zone.isActive) continue;

                float dist = Vector3.Distance(playerTransform.position, zone.transform.position);
                if (dist < zone.radius && dist < closestDist)
                {
                    closestDist = dist;
                    closestZone = zone;
                }
            }

            if (closestZone != currentZone)
            {
                currentZone = closestZone;
                OnZoneEntered?.Invoke(currentZone);
            }

            // Calculate blend factor for zone edges
            if (currentZone)
            {
                float edgeDist = currentZone.radius - closestDist;
                zoneBlendFactor = Mathf.Clamp01(edgeDist / zoneBlendDistance);
                ApplyZoneLighting(currentZone);
            }
        }

        void ApplyZoneLighting(LightZone zone)
        {
            if (!zone) return;

            // Blend zone ambient with base
            Color zoneAmbient = Color.Lerp(ambientDark, zone.ambientColor, zoneBlendFactor);
            targetAmbient = Color.Lerp(zoneAmbient, ambientPanic, currentFearLevel * fearColorShift);

            // Apply zone brightness modifier
            globalBrightness = Mathf.Lerp(globalBrightness, zone.brightnessModifier, Time.deltaTime * 3f);

            // Activate zone-specific lights
            foreach (var zoneLight in zone.zoneLights)
            {
                if (zoneLight) zoneLight.enabled = true;
            }
        }

        public void RegisterZone(LightZone zone) { if (!lightZones.Contains(zone)) lightZones.Add(zone); }
        public void UnregisterZone(LightZone zone) => lightZones.Remove(zone);

        #endregion

        #region Volumetrics

        void UpdateVolumetrics()
        {
            if (!enableVolumetrics) return;

            // Zone-based fog adjustment
            float zoneInfluence = currentZone?.brightnessModifier ?? 1f;
            float baseDensity = volumetricDensity * Mathf.Lerp(1.2f, 0.7f, zoneInfluence);
            
            // Increase fog density during fear
            float targetDensity = baseDensity * (1f + currentFearLevel * 0.6f);
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, targetDensity, Time.deltaTime * 2f);

            // Dynamic fog color - lighter in safe zones, darker in danger
            Color baseFogColor = Color.Lerp(volumetricColor, new Color(0.06f, 0.07f, 0.1f), zoneInfluence);
            Color targetFogColor = Color.Lerp(baseFogColor, ambientPanic * 0.5f, currentFearLevel * 0.4f);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, targetFogColor, Time.deltaTime * 2f);
        }

        #endregion

        #region Public API

        /// <summary>Dramatic light kill for jump scares</summary>
        public void KillAllLights(float duration = 1f) => StartCoroutine(LightKillSequence(duration));

        System.Collections.IEnumerator LightKillSequence(float duration)
        {
            float originalBrightness = globalBrightness;
            Color originalAmbient = RenderSettings.ambientLight;
            float? originalMoonIntensity = moonlight?.intensity;

            // Kill lights
            globalBrightness = 0.05f;
            RenderSettings.ambientLight = Color.black;
            if (moonlight) moonlight.intensity = 0f;
            if (flashlight) flashlight.enabled = false;

            foreach (var fl in flickerLights) fl?.ForceOff();

            yield return new WaitForSeconds(duration);

            // Restore
            globalBrightness = originalBrightness;
            RenderSettings.ambientLight = originalAmbient;
            if (moonlight && originalMoonIntensity.HasValue) moonlight.intensity = originalMoonIntensity.Value;
            if (flashlight && flashlightOn) flashlight.enabled = true;

            foreach (var fl in flickerLights) fl?.RestoreState();
        }

        /// <summary>Pulse lighting for dramatic moments</summary>
        public void PulseLighting(Color pulseColor, float intensity = 2f, float duration = 0.3f) =>
            StartCoroutine(LightPulseSequence(pulseColor, intensity, duration));

        System.Collections.IEnumerator LightPulseSequence(Color pulseColor, float intensity, float duration)
        {
            Color originalAmbient = RenderSettings.ambientLight;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                float t = elapsed / duration;
                float curve = Mathf.Sin(t * Mathf.PI);
                RenderSettings.ambientLight = Color.Lerp(originalAmbient, pulseColor * intensity, curve);
                elapsed += Time.deltaTime;
                yield return null;
            }

            RenderSettings.ambientLight = originalAmbient;
        }

        /// <summary>Strobe effect for panic moments</summary>
        public void StrobeLighting(int flashes = 5, float interval = 0.1f) =>
            StartCoroutine(StrobeSequence(flashes, interval));

        System.Collections.IEnumerator StrobeSequence(int flashes, float interval)
        {
            Color originalAmbient = RenderSettings.ambientLight;

            for (int i = 0; i < flashes; i++)
            {
                RenderSettings.ambientLight = Color.white * 0.5f;
                yield return new WaitForSeconds(interval * 0.3f);
                RenderSettings.ambientLight = Color.black;
                yield return new WaitForSeconds(interval * 0.7f);
            }

            RenderSettings.ambientLight = originalAmbient;
        }

        /// <summary>Set overall brightness (0-1)</summary>
        public void SetGlobalBrightness(float brightness) => globalBrightness = Mathf.Clamp01(brightness);

        /// <summary>Get current brightness</summary>
        public float GetGlobalBrightness() => globalBrightness;

        /// <summary>Check if player is in a safe zone</summary>
        public bool IsInSafeZone() => currentZone && currentZone.isSafeZone;

        #endregion

        void OnDestroy() { if (Instance == this) Instance = null; }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            foreach (var zone in lightZones)
            {
                if (!zone) continue;
                Gizmos.color = zone.isSafeZone ? Color.green * 0.5f : Color.red * 0.5f;
                Gizmos.DrawWireSphere(zone.transform.position, zone.radius);
            }
        }
#endif
    }
}
