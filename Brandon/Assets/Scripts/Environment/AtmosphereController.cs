using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;
using Brandon.Core;
using Brandon.Enemy;
using System.Collections;

namespace Brandon.Environment
{
    /// <summary>
    /// Dynamic atmosphere controller managing fog, lighting, ambient sounds,
    /// and environmental tension based on game state and player proximity to danger.
    /// </summary>
    public class AtmosphereController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Light mainDirectionalLight;
        [SerializeField] private Light[] ambientLights;
        [SerializeField] private BrandonAI brandon;
        [SerializeField] private Transform player;
        [SerializeField] private PostProcessVolume postProcessVolume;
        
        [Header("Fog Settings")]
        [SerializeField] private bool useFog = true;
        [SerializeField] private Color baseFogColor = new(0.02f, 0.02f, 0.03f);
        [SerializeField] private Color dangerFogColor = new(0.05f, 0.01f, 0.01f);
        [SerializeField] private float baseFogDensity = 0.04f;
        [SerializeField] private float dangerFogDensity = 0.07f;
        [SerializeField] private float fogTransitionSpeed = 1f;
        
        [Header("Lighting")]
        [SerializeField] private Color baseLightColor = new(0.15f, 0.15f, 0.2f);
        [SerializeField] private Color dangerLightColor = new(0.2f, 0.08f, 0.05f);
        [SerializeField] private float baseLightIntensity = 0.3f;
        [SerializeField] private float dangerLightIntensity = 0.15f;
        [SerializeField] private Color baseAmbientColor = new(0.03f, 0.03f, 0.05f);
        [SerializeField] private Color dangerAmbientColor = new(0.05f, 0.02f, 0.02f);
        
        [Header("Dynamic Weather")]
        [SerializeField] private bool enableDynamicWeather = true;
        [SerializeField] private ParticleSystem fogParticles;
        [SerializeField] private ParticleSystem dustParticles;
        [SerializeField] private AudioSource windAmbience;
        [SerializeField] private float weatherChangeInterval = 60f;
        
        [Header("Tension Zones")]
        [SerializeField] private Transform[] tensionZones;
        [SerializeField] private float tensionZoneRadius = 10f;
        [SerializeField] private float tensionZoneMultiplier = 1.5f;
        
        [Header("Time of Day (Optional)")]
        [SerializeField] private bool enableTimeProgression;
        [SerializeField] private float dayDuration = 600f;
        [SerializeField] private Gradient skyColorGradient;
        [SerializeField] private AnimationCurve lightIntensityCurve;
        
        [Header("Audio Atmosphere")]
        [SerializeField] private AudioSource[] ambientSources;
        [SerializeField] private AudioClip[] forestAmbience;
        [SerializeField] private AudioClip[] tensionStingers;
        [SerializeField] private float stingerCooldown = 30f;

        // State
        private float currentTension;
        private float targetTension;
        private float weatherTimer;
        private float timeOfDay;
        private float stingerTimer;
        private int currentWeatherState;
        private bool isNearTensionZone;
        
        // Cached values
        private float originalFogDensity;
        private Color originalFogColor;

        void Start()
        {
            CacheReferences();
            InitializeFog();
            InitializeLighting();
            SubscribeToEvents();
            
            if (enableDynamicWeather)
                StartCoroutine(WeatherCycle());
            
            StartCoroutine(TensionStingerLoop());
        }

        void CacheReferences()
        {
            if (!brandon) brandon = FindFirstObjectByType<BrandonAI>();
            if (!player)
            {
                var playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj) player = playerObj.transform;
            }
            if (!mainDirectionalLight) mainDirectionalLight = FindFirstObjectByType<Light>();
        }

        void InitializeFog()
        {
            if (!useFog) return;
            
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = baseFogColor;
            RenderSettings.fogDensity = baseFogDensity;
            
            originalFogColor = baseFogColor;
            originalFogDensity = baseFogDensity;
        }

        void InitializeLighting()
        {
            if (mainDirectionalLight)
            {
                mainDirectionalLight.color = baseLightColor;
                mainDirectionalLight.intensity = baseLightIntensity;
            }
            
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = baseAmbientColor;
        }

        void SubscribeToEvents()
        {
            if (!brandon) return;
            
            brandon.OnChaseStarted += OnChaseStarted;
            brandon.OnChaseLost += OnChaseLost;
            brandon.OnPlayerCaught += OnPlayerCaught;
            brandon.OnTeleported += OnBrandonTeleported;
        }

        void Update()
        {
            if (GameManager.Instance?.IsPaused == true) return;
            
            CalculateTension();
            UpdateFog();
            UpdateLighting();
            UpdateParticles();
            UpdateAudio();
            
            if (enableTimeProgression)
                UpdateTimeOfDay();
        }

        #region Tension System

        void CalculateTension()
        {
            float baseTension = 0f;
            
            // Brandon proximity
            if (brandon && player)
            {
                float distance = Vector3.Distance(brandon.transform.position, player.position);
                float proximityTension = 1f - Mathf.Clamp01(distance / 30f);
                baseTension = Mathf.Max(baseTension, proximityTension);
                
                // Extra tension during chase
                if (brandon.IsChasing) baseTension = Mathf.Max(baseTension, 0.7f);
                if (brandon.IsStalking) baseTension = Mathf.Max(baseTension, 0.4f);
            }
            
            // Tension zones
            isNearTensionZone = false;
            if (player && tensionZones != null)
            {
                foreach (var zone in tensionZones)
                {
                    if (!zone) continue;
                    float dist = Vector3.Distance(player.position, zone.position);
                    if (dist < tensionZoneRadius)
                    {
                        isNearTensionZone = true;
                        float zoneTension = (1f - dist / tensionZoneRadius) * tensionZoneMultiplier;
                        baseTension = Mathf.Max(baseTension, zoneTension * 0.5f);
                    }
                }
            }
            
            // Page progress tension
            if (PageManager.Instance)
            {
                float progress = (float)PageManager.Instance.CollectedCount / PageManager.Instance.TotalPages;
                baseTension += progress * 0.2f; // Gradually increases
            }
            
            targetTension = Mathf.Clamp01(baseTension);
            currentTension = Mathf.Lerp(currentTension, targetTension, Time.deltaTime * 2f);
        }

        #endregion

        #region Fog

        void UpdateFog()
        {
            if (!useFog) return;
            
            // Interpolate fog based on tension
            Color targetFogColor = Color.Lerp(baseFogColor, dangerFogColor, currentTension);
            float targetDensity = Mathf.Lerp(baseFogDensity, dangerFogDensity, currentTension);
            
            // Weather influence
            targetDensity *= GetWeatherFogMultiplier();
            
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, targetFogColor, Time.deltaTime * fogTransitionSpeed);
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, targetDensity, Time.deltaTime * fogTransitionSpeed);
        }

        float GetWeatherFogMultiplier()
        {
            return currentWeatherState switch
            {
                0 => 1f,     // Clear
                1 => 1.3f,   // Misty
                2 => 1.6f,   // Heavy fog
                _ => 1f
            };
        }

        #endregion

        #region Lighting

        void UpdateLighting()
        {
            // Main light
            if (mainDirectionalLight)
            {
                Color targetColor = Color.Lerp(baseLightColor, dangerLightColor, currentTension);
                float targetIntensity = Mathf.Lerp(baseLightIntensity, dangerLightIntensity, currentTension);
                
                // Flicker during high tension
                if (currentTension > 0.7f)
                {
                    float flicker = Random.value > 0.95f ? 0.7f : 1f;
                    targetIntensity *= flicker;
                }
                
                mainDirectionalLight.color = Color.Lerp(mainDirectionalLight.color, targetColor, Time.deltaTime * 2f);
                mainDirectionalLight.intensity = Mathf.Lerp(mainDirectionalLight.intensity, targetIntensity, Time.deltaTime * 3f);
            }
            
            // Ambient light
            Color targetAmbient = Color.Lerp(baseAmbientColor, dangerAmbientColor, currentTension);
            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, targetAmbient, Time.deltaTime * 2f);
            
            // Ambient lights array
            if (ambientLights == null) return;
            foreach (var light in ambientLights)
            {
                if (!light) continue;
                float intensityMod = 1f - currentTension * 0.3f;
                light.intensity = Mathf.Lerp(light.intensity, intensityMod, Time.deltaTime * 2f);
            }
        }

        void UpdateTimeOfDay()
        {
            timeOfDay += Time.deltaTime / dayDuration;
            if (timeOfDay >= 1f) timeOfDay = 0f;
            
            if (mainDirectionalLight)
            {
                // Rotate sun
                float sunAngle = timeOfDay * 360f - 90f;
                mainDirectionalLight.transform.rotation = Quaternion.Euler(sunAngle, 170f, 0f);
                
                // Sky color
                if (skyColorGradient != null)
                    RenderSettings.ambientLight = skyColorGradient.Evaluate(timeOfDay);
                
                // Intensity curve
                if (lightIntensityCurve != null)
                    mainDirectionalLight.intensity = lightIntensityCurve.Evaluate(timeOfDay) * baseLightIntensity;
            }
        }

        #endregion

        #region Particles

        void UpdateParticles()
        {
            // Fog particles
            if (fogParticles)
            {
                var emission = fogParticles.emission;
                float rate = currentWeatherState == 2 ? 50f : (currentWeatherState == 1 ? 25f : 10f);
                rate *= (1f + currentTension * 0.5f);
                emission.rateOverTime = rate;
                
                var main = fogParticles.main;
                main.startColor = Color.Lerp(Color.gray, dangerFogColor, currentTension * 0.3f);
            }
            
            // Dust particles
            if (dustParticles)
            {
                var emission = dustParticles.emission;
                emission.rateOverTime = currentTension > 0.5f ? 20f : 5f;
            }
        }

        #endregion

        #region Audio

        void UpdateAudio()
        {
            // Wind ambience
            if (windAmbience)
            {
                float targetVol = 0.2f + currentWeatherState * 0.1f + currentTension * 0.1f;
                windAmbience.volume = Mathf.Lerp(windAmbience.volume, targetVol, Time.deltaTime);
                windAmbience.pitch = Mathf.Lerp(0.9f, 1.1f, currentTension);
            }
            
            // Ambient layers
            if (ambientSources == null) return;
            for (int i = 0; i < ambientSources.Length; i++)
            {
                var src = ambientSources[i];
                if (!src) continue;
                
                float baseVol = 0.15f;
                // Tension affects different layers
                float tensionMod = i == 0 ? (1f - currentTension * 0.3f) : (currentTension * 0.5f);
                src.volume = Mathf.Lerp(src.volume, baseVol * tensionMod, Time.deltaTime * 2f);
            }
        }

        IEnumerator TensionStingerLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(stingerCooldown);
                
                // Random stinger when tension is moderate
                if (currentTension > 0.3f && currentTension < 0.7f && tensionStingers?.Length > 0)
                {
                    if (Random.value < 0.3f)
                        PlayStinger();
                }
            }
        }

        void PlayStinger()
        {
            if (tensionStingers == null || tensionStingers.Length == 0) return;
            
            var clip = tensionStingers[Random.Range(0, tensionStingers.Length)];
            if (clip && ambientSources?.Length > 0)
            {
                var src = ambientSources[0];
                if (src) src.PlayOneShot(clip, 0.4f);
            }
        }

        #endregion

        #region Weather

        IEnumerator WeatherCycle()
        {
            while (true)
            {
                yield return new WaitForSeconds(weatherChangeInterval + Random.Range(-10f, 20f));
                
                // Transition to new weather state
                int newState = Random.Range(0, 3);
                yield return StartCoroutine(TransitionWeather(newState));
            }
        }

        IEnumerator TransitionWeather(int newState)
        {
            float duration = 10f;
            float elapsed = 0f;
            int oldState = currentWeatherState;
            
            while (elapsed < duration)
            {
                float t = elapsed / duration;
                currentWeatherState = t < 0.5f ? oldState : newState;
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            currentWeatherState = newState;
            Debug.Log($"[Atmosphere] Weather changed to state {newState}");
        }

        #endregion

        #region Events

        void OnChaseStarted()
        {
            // Immediate atmosphere shift
            StartCoroutine(ChaseAtmosphereShift());
        }

        void OnChaseLost()
        {
            // Gradual return to normal (handled by tension system)
        }

        void OnPlayerCaught()
        {
            StartCoroutine(DeathAtmosphere());
        }

        void OnBrandonTeleported()
        {
            // Brief atmospheric disturbance
            StartCoroutine(TeleportDisturbance());
        }

        IEnumerator ChaseAtmosphereShift()
        {
            // Quick fog thickening
            float originalDensity = RenderSettings.fogDensity;
            float peakDensity = dangerFogDensity * 1.2f;
            
            float elapsed = 0f;
            while (elapsed < 0.5f)
            {
                RenderSettings.fogDensity = Mathf.Lerp(originalDensity, peakDensity, elapsed / 0.5f);
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        IEnumerator DeathAtmosphere()
        {
            float elapsed = 0f;
            Color deathFogColor = new(0.1f, 0f, 0f);
            
            while (elapsed < 2f)
            {
                float t = elapsed / 2f;
                
                RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, deathFogColor, t);
                RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, 0.15f, t);
                
                if (mainDirectionalLight)
                    mainDirectionalLight.intensity = Mathf.Lerp(mainDirectionalLight.intensity, 0f, t);
                
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        IEnumerator TeleportDisturbance()
        {
            // Brief static-like fog burst
            Color originalFog = RenderSettings.fogColor;
            RenderSettings.fogColor = Color.white * 0.3f;
            RenderSettings.fogDensity *= 1.5f;
            
            yield return new WaitForSeconds(0.15f);
            
            RenderSettings.fogColor = originalFog;
        }

        #endregion

        void OnDestroy()
        {
            if (!brandon) return;
            
            brandon.OnChaseStarted -= OnChaseStarted;
            brandon.OnChaseLost -= OnChaseLost;
            brandon.OnPlayerCaught -= OnPlayerCaught;
            brandon.OnTeleported -= OnBrandonTeleported;
        }

        void OnDrawGizmosSelected()
        {
            // Draw tension zones
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.3f);
            if (tensionZones == null) return;
            
            foreach (var zone in tensionZones)
            {
                if (zone) Gizmos.DrawWireSphere(zone.position, tensionZoneRadius);
            }
        }
    }
}
