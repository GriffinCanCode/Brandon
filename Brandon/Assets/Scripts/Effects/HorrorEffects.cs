using UnityEngine;
using UnityEngine.UI;
using Brandon.Core;
using Brandon.Enemy;
using Brandon.UI;
using Brandon.Lighting;
using System.Collections;

namespace Brandon.Effects
{
    /// <summary>
    /// Advanced horror atmosphere system with dynamic fear-based effects,
    /// glitch distortions, chromatic aberration simulation, and proximity terror.
    /// </summary>
    public class HorrorEffects : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private BrandonAI brandon;
        [SerializeField] private GameUI gameUI;
        
        [Header("Overlays")]
        [SerializeField] private Image vignetteOverlay;
        [SerializeField] private Image staticOverlay;
        [SerializeField] private Image glitchOverlay;
        [SerializeField] private Image chromaticLeft;
        [SerializeField] private Image chromaticRight;
        [SerializeField] private Image scanlineOverlay;
        [SerializeField] private Image bloodOverlay;
        
        [Header("Screen Shake")]
        [SerializeField] private float maxShakeIntensity = 0.2f;
        [SerializeField] private float shakeFrequency = 30f;
        [SerializeField] private AnimationCurve shakeDecay;
        
        [Header("Proximity Settings")]
        [SerializeField] private float maxFearRange = 25f;
        [SerializeField] private float panicRange = 8f;
        
        [Header("Visual Effects")]
        [SerializeField] private float maxVignetteAlpha = 0.75f;
        [SerializeField] private float maxStaticAlpha = 0.35f;
        [SerializeField] private float maxChromaticOffset = 8f;
        [SerializeField] private Color fearVignetteColor = new(0.08f, 0f, 0f, 1f);
        [SerializeField] private Color panicVignetteColor = new(0.2f, 0f, 0f, 1f);
        
        [Header("Glitch Settings")]
        [SerializeField] private float glitchChance = 0.1f;
        [SerializeField] private float glitchDuration = 0.15f;
        [SerializeField] private float maxGlitchOffset = 25f;
        
        [Header("Drunk Effect (Proximity Aura)")]
        [SerializeField] private float drunkRange = 15f;
        [SerializeField] private float maxDrunkSway = 3f;
        [SerializeField] private float drunkSwaySpeed = 1.2f;
        [SerializeField] private float maxDrunkRoll = 8f;
        [SerializeField] private float maxDrunkFOVPulse = 12f;
        [SerializeField] private float drunkDoubleVisionOffset = 15f;
        [SerializeField] private Image drunkBlurOverlay;
        
        [Header("Audio")]
        [SerializeField] private AudioSource ambientDrone;
        [SerializeField] private AudioSource staticNoise;
        [SerializeField] private AudioSource heartbeatSound;
        [SerializeField] private AudioSource jumpScareSound;
        [SerializeField] private AudioSource chaseMusic;

        // State
        private Vector3 originalCameraPosition;
        private Quaternion originalCameraRotation;
        private float currentFearLevel;
        private float targetFearLevel;
        private float shakeTimer;
        private float glitchTimer;
        private float staticTimer;
        private float chromaticTimer;
        private bool isShaking;
        private bool isGlitching;
        private bool isPanicking;
        private bool wasChasing;
        
        // Drunk effect state
        private float drunkIntensity;
        private float drunkSwayTimer;
        private float baseFOV;
        
        // Cached transforms for chromatic aberration
        private RectTransform chromaticLeftRT;
        private RectTransform chromaticRightRT;
        private Vector2 chromaticLeftOrigin;
        private Vector2 chromaticRightOrigin;

        public float FearLevel => currentFearLevel;
        public bool IsPanicking => isPanicking;
        public float DrunkIntensity => drunkIntensity;

        void Start()
        {
            mainCamera ??= Camera.main;
            brandon ??= FindFirstObjectByType<BrandonAI>();
            gameUI ??= FindFirstObjectByType<GameUI>();
            
            if (mainCamera)
            {
                originalCameraPosition = mainCamera.transform.localPosition;
                originalCameraRotation = mainCamera.transform.localRotation;
                baseFOV = mainCamera.fieldOfView;
            }

            CacheChromaticTransforms();
            InitializeOverlays();
            SubscribeToEvents();
            
            // Start ambient effects
            StartCoroutine(AmbientGlitchLoop());
            StartCoroutine(StaticFlickerLoop());
        }

        void CacheChromaticTransforms()
        {
            if (chromaticLeft)
            {
                chromaticLeftRT = chromaticLeft.GetComponent<RectTransform>();
                chromaticLeftOrigin = chromaticLeftRT.anchoredPosition;
            }
            if (chromaticRight)
            {
                chromaticRightRT = chromaticRight.GetComponent<RectTransform>();
                chromaticRightOrigin = chromaticRightRT.anchoredPosition;
            }
        }

        void InitializeOverlays()
        {
            SetOverlayAlpha(vignetteOverlay, 0.1f);
            SetOverlayAlpha(staticOverlay, 0f);
            SetOverlayAlpha(glitchOverlay, 0f);
            SetOverlayAlpha(scanlineOverlay, 0.04f);
            SetOverlayAlpha(bloodOverlay, 0f);
            SetOverlayAlpha(chromaticLeft, 0f);
            SetOverlayAlpha(chromaticRight, 0f);
            SetOverlayAlpha(drunkBlurOverlay, 0f);
        }

        void SubscribeToEvents()
        {
            if (!brandon) return;
            
            brandon.OnChaseStarted += OnChaseStarted;
            brandon.OnChaseLost += OnChaseLost;
            brandon.OnPlayerCaught += OnPlayerCaught;
        }

        void Update()
        {
            if (GameManager.Instance?.IsPaused == true) return;
            
            UpdateFearLevel();
            UpdateDrunkEffect();
            UpdateScreenShake();
            UpdateVignette();
            UpdateStaticEffect();
            UpdateChromaticAberration();
            UpdateGlitchEffect();
            UpdateScanlines();
            UpdateAudio();
            
            // Sync fear to UI
            gameUI?.SetFearLevel(currentFearLevel);
        }

        #region Fear Calculation

        void UpdateFearLevel()
        {
            if (!brandon) return;
            
            float distance = brandon.DistanceToPlayer;
            
            // Base fear from proximity (inverse square for more dramatic close-range effect)
            float proximity = 1f - Mathf.Clamp01(distance / maxFearRange);
            float baseFear = proximity * proximity;
            
            // Amplify during chase
            if (brandon.IsChasing)
            {
                baseFear = Mathf.Max(baseFear, 0.6f);
                baseFear += 0.2f * Mathf.Sin(Time.time * 3f); // Pulsing during chase
            }
            
            // Panic mode when very close
            isPanicking = distance < panicRange;
            if (isPanicking)
            {
                baseFear = Mathf.Max(baseFear, 0.85f);
            }
            
            targetFearLevel = Mathf.Clamp01(baseFear);
            
            // Smooth transition (faster increase, slower decrease for lingering dread)
            float lerpSpeed = targetFearLevel > currentFearLevel ? 4f : 1.5f;
            currentFearLevel = Mathf.Lerp(currentFearLevel, targetFearLevel, Time.deltaTime * lerpSpeed);
        }

        #endregion

        #region Drunk Effect

        void UpdateDrunkEffect()
        {
            if (!brandon || !mainCamera) return;
            
            float distance = brandon.DistanceToPlayer;
            
            // Calculate drunk intensity (inverse of distance, capped at drunkRange)
            float targetDrunk = distance < drunkRange 
                ? Mathf.Pow(1f - (distance / drunkRange), 1.5f) 
                : 0f;
            
            // Smooth transition
            drunkIntensity = Mathf.Lerp(drunkIntensity, targetDrunk, Time.deltaTime * 2f);
            
            if (drunkIntensity < 0.01f) return;
            
            drunkSwayTimer += Time.deltaTime * drunkSwaySpeed;
            
            // === Camera sway (slow, nauseating wobble) ===
            float swayX = Mathf.Sin(drunkSwayTimer * 0.7f) * maxDrunkSway * drunkIntensity;
            float swayY = Mathf.Sin(drunkSwayTimer * 0.5f + 1.3f) * maxDrunkSway * 0.6f * drunkIntensity;
            
            // === Screen roll/tilt (drunk stumbling feel) ===
            float roll = Mathf.Sin(drunkSwayTimer * 0.4f + 0.5f) * maxDrunkRoll * drunkIntensity;
            roll += Mathf.Sin(drunkSwayTimer * 1.1f) * maxDrunkRoll * 0.3f * drunkIntensity; // High-freq wobble
            
            // Apply to camera (combined with shake if active)
            Vector3 drunkOffset = new(swayX * 0.02f, swayY * 0.015f, 0f);
            Quaternion drunkRotation = Quaternion.Euler(swayY * 0.5f, swayX * 0.3f, roll);
            
            // Blend with existing camera state
            mainCamera.transform.localPosition += drunkOffset;
            mainCamera.transform.localRotation *= drunkRotation;
            
            // === FOV pulse (breathing/disorientation) ===
            float fovPulse = Mathf.Sin(drunkSwayTimer * 0.6f) * maxDrunkFOVPulse * drunkIntensity;
            fovPulse += Mathf.Sin(drunkSwayTimer * 1.7f) * maxDrunkFOVPulse * 0.2f * drunkIntensity;
            mainCamera.fieldOfView = baseFOV + fovPulse;
            
            // === Double vision via chromatic offset boost ===
            if (chromaticLeftRT && chromaticRightRT)
            {
                float doubleOffset = drunkDoubleVisionOffset * drunkIntensity;
                doubleOffset += Mathf.Sin(drunkSwayTimer * 2f) * doubleOffset * 0.3f;
                
                chromaticLeftRT.anchoredPosition += new Vector2(-doubleOffset * 0.5f, Mathf.Sin(drunkSwayTimer) * 2f * drunkIntensity);
                chromaticRightRT.anchoredPosition += new Vector2(doubleOffset * 0.5f, -Mathf.Sin(drunkSwayTimer) * 2f * drunkIntensity);
                
                // Boost chromatic alpha when drunk
                float drunkAlpha = drunkIntensity * 0.35f;
                SetOverlayAlpha(chromaticLeft, Mathf.Max(chromaticLeft.color.a, drunkAlpha));
                SetOverlayAlpha(chromaticRight, Mathf.Max(chromaticRight.color.a, drunkAlpha));
            }
            
            // === Blur overlay (optional soft blur effect) ===
            if (drunkBlurOverlay)
            {
                float blurAlpha = drunkIntensity * 0.25f;
                blurAlpha += Mathf.Sin(drunkSwayTimer * 1.5f) * 0.05f * drunkIntensity; // Pulse
                SetOverlayAlpha(drunkBlurOverlay, blurAlpha);
            }
        }

        #endregion

        #region Screen Shake

        void UpdateScreenShake()
        {
            if (!mainCamera) return;
            
            bool shouldShake = currentFearLevel > 0.4f || isShaking;
            
            if (shouldShake && GameManager.Instance?.Settings?.enableScreenShake != false)
            {
                shakeTimer += Time.deltaTime * shakeFrequency;
                
                float intensity = maxShakeIntensity * currentFearLevel;
                if (isPanicking) intensity *= 1.5f;
                
                // Perlin noise for organic shake
                Vector3 shake = new Vector3(
                    (Mathf.PerlinNoise(shakeTimer, 0f) - 0.5f) * 2f,
                    (Mathf.PerlinNoise(0f, shakeTimer) - 0.5f) * 2f,
                    0f
                ) * intensity;
                
                // Add high-frequency tremor at high fear
                if (currentFearLevel > 0.7f)
                {
                    shake += Random.insideUnitSphere * intensity * 0.3f;
                }
                
                mainCamera.transform.localPosition = originalCameraPosition + shake;
                
                // Subtle rotation shake
                float rotIntensity = intensity * 0.5f;
                mainCamera.transform.localRotation = originalCameraRotation * 
                    Quaternion.Euler(
                        (Mathf.PerlinNoise(shakeTimer * 0.5f, 1f) - 0.5f) * rotIntensity,
                        0f,
                        (Mathf.PerlinNoise(1f, shakeTimer * 0.5f) - 0.5f) * rotIntensity
                    );
            }
            else
            {
                // Return to original position
                mainCamera.transform.localPosition = Vector3.Lerp(
                    mainCamera.transform.localPosition,
                    originalCameraPosition,
                    Time.deltaTime * 8f
                );
                mainCamera.transform.localRotation = Quaternion.Slerp(
                    mainCamera.transform.localRotation,
                    originalCameraRotation,
                    Time.deltaTime * 8f
                );
            }
            
            // Reset FOV when no drunk effect
            if (drunkIntensity < 0.01f)
                mainCamera.fieldOfView = Mathf.Lerp(mainCamera.fieldOfView, baseFOV, Time.deltaTime * 4f);
        }

        #endregion

        #region Visual Effects

        void UpdateVignette()
        {
            if (!vignetteOverlay) return;
            
            float targetAlpha = Mathf.Lerp(0.1f, maxVignetteAlpha, currentFearLevel);
            
            // Pulse at high fear
            if (currentFearLevel > 0.6f)
            {
                float pulse = Mathf.Sin(Time.time * 4f) * 0.1f;
                targetAlpha += pulse;
            }
            
            var c = vignetteOverlay.color;
            c.a = Mathf.Lerp(c.a, targetAlpha, Time.deltaTime * 4f);
            
            // Color shift based on fear intensity
            Color targetColor = Color.Lerp(fearVignetteColor, panicVignetteColor, currentFearLevel);
            c.r = Mathf.Lerp(c.r, targetColor.r, Time.deltaTime * 3f);
            c.g = Mathf.Lerp(c.g, targetColor.g, Time.deltaTime * 3f);
            c.b = Mathf.Lerp(c.b, targetColor.b, Time.deltaTime * 3f);
            
            vignetteOverlay.color = c;
        }

        void UpdateStaticEffect()
        {
            if (!staticOverlay) return;
            
            staticTimer += Time.deltaTime * 8f;
            
            // Static activates at higher fear levels
            float staticThreshold = 0.5f;
            float targetAlpha = 0f;
            
            if (currentFearLevel > staticThreshold)
            {
                float intensity = (currentFearLevel - staticThreshold) / (1f - staticThreshold);
                float noise = Mathf.PerlinNoise(staticTimer, staticTimer * 0.7f);
                targetAlpha = intensity * maxStaticAlpha * noise;
                
                // Random bursts
                if (Random.value < currentFearLevel * 0.02f)
                {
                    targetAlpha = maxStaticAlpha;
                }
            }
            
            var c = staticOverlay.color;
            c.a = Mathf.Lerp(c.a, targetAlpha, Time.deltaTime * 12f);
            staticOverlay.color = c;
        }

        void UpdateChromaticAberration()
        {
            if (!chromaticLeftRT || !chromaticRightRT) return;
            
            chromaticTimer += Time.deltaTime * 5f;
            
            // Chromatic aberration kicks in at higher fear
            float chromaticThreshold = 0.6f;
            float offset = 0f;
            float alpha = 0f;
            
            if (currentFearLevel > chromaticThreshold || isGlitching)
            {
                float intensity = isGlitching ? 1f : (currentFearLevel - chromaticThreshold) / (1f - chromaticThreshold);
                offset = maxChromaticOffset * intensity;
                alpha = intensity * 0.4f;
                
                // Add noise for organic feel
                float noise = Mathf.PerlinNoise(chromaticTimer, 0f) - 0.5f;
                offset += noise * maxChromaticOffset * 0.3f * intensity;
            }
            
            chromaticLeftRT.anchoredPosition = chromaticLeftOrigin + new Vector2(-offset, 0);
            chromaticRightRT.anchoredPosition = chromaticRightOrigin + new Vector2(offset, 0);
            
            SetOverlayAlpha(chromaticLeft, alpha);
            SetOverlayAlpha(chromaticRight, alpha);
        }

        void UpdateGlitchEffect()
        {
            if (!glitchOverlay) return;
            
            if (isGlitching)
            {
                glitchTimer -= Time.deltaTime;
                
                // Random offset during glitch
                var rt = glitchOverlay.GetComponent<RectTransform>();
                if (rt)
                {
                    rt.anchoredPosition = new Vector2(
                        Random.Range(-maxGlitchOffset, maxGlitchOffset),
                        Random.Range(-5f, 5f)
                    );
                }
                
                // Flickering alpha
                SetOverlayAlpha(glitchOverlay, Random.Range(0.1f, 0.4f));
                
                if (glitchTimer <= 0f)
                {
                    isGlitching = false;
                    SetOverlayAlpha(glitchOverlay, 0f);
                    if (glitchOverlay.TryGetComponent<RectTransform>(out var glitchRT))
                        glitchRT.anchoredPosition = Vector2.zero;
                }
            }
        }

        void UpdateScanlines()
        {
            if (!scanlineOverlay) return;
            
            // Subtle scanline scrolling via UV offset (requires material support)
            float scroll = Time.time * 30f % 100f;
            scanlineOverlay.material?.SetFloat("_Offset", scroll);
            
            // Slightly increase scanline visibility at high fear
            float alpha = Mathf.Lerp(0.04f, 0.08f, currentFearLevel);
            SetOverlayAlpha(scanlineOverlay, alpha);
        }

        #endregion

        #region Audio

        void UpdateAudio()
        {
            // Ambient drone
            if (ambientDrone)
            {
                ambientDrone.volume = Mathf.Lerp(0.1f, 0.4f, currentFearLevel);
                ambientDrone.pitch = Mathf.Lerp(0.9f, 1.1f, currentFearLevel);
            }
            
            // Static noise
            if (staticNoise)
            {
                float staticVol = currentFearLevel > 0.5f ? (currentFearLevel - 0.5f) * 0.4f : 0f;
                staticNoise.volume = Mathf.Lerp(staticNoise.volume, staticVol, Time.deltaTime * 5f);
                
                if (staticVol > 0.01f && !staticNoise.isPlaying) staticNoise.Play();
                else if (staticVol <= 0.01f && staticNoise.isPlaying) staticNoise.Stop();
            }
            
            // Heartbeat
            if (heartbeatSound)
            {
                float heartVol = currentFearLevel > 0.3f ? (currentFearLevel - 0.3f) * 0.6f : 0f;
                heartbeatSound.volume = heartVol;
                heartbeatSound.pitch = Mathf.Lerp(0.8f, 1.3f, currentFearLevel);
                
                if (heartVol > 0.01f && !heartbeatSound.isPlaying) heartbeatSound.Play();
            }
            
            // Chase music
            if (chaseMusic && brandon)
            {
                bool shouldPlay = brandon.IsChasing;
                if (shouldPlay && !chaseMusic.isPlaying)
                {
                    chaseMusic.Play();
                    chaseMusic.volume = 0f;
                }
                
                if (chaseMusic.isPlaying)
                {
                    float targetVol = shouldPlay ? 0.5f : 0f;
                    chaseMusic.volume = Mathf.Lerp(chaseMusic.volume, targetVol, Time.deltaTime * 2f);
                    
                    if (!shouldPlay && chaseMusic.volume < 0.01f)
                        chaseMusic.Stop();
                }
            }
        }

        #endregion

        #region Event Handlers

        void OnChaseStarted()
        {
            isShaking = true;
            StartCoroutine(ChaseStartSequence());
            
            // Track chase state change
            if (!wasChasing)
            {
                wasChasing = true;
                TriggerGlitch(0.3f);
            }
        }

        void OnChaseLost()
        {
            isShaking = false;
            wasChasing = false;
            
            // Relief but lingering tension
            StartCoroutine(ChaseEndSequence());
        }

        void OnPlayerCaught()
        {
            StartCoroutine(CaughtSequence());
        }

        IEnumerator ChaseStartSequence()
        {
            // Dramatic pulse
            TriggerGlitch(0.2f);
            
            if (bloodOverlay)
            {
                SetOverlayAlpha(bloodOverlay, 0.15f);
                yield return new WaitForSeconds(0.2f);
                
                float elapsed = 0f;
                while (elapsed < 0.5f)
                {
                    SetOverlayAlpha(bloodOverlay, Mathf.Lerp(0.15f, 0f, elapsed / 0.5f));
                    elapsed += Time.deltaTime;
                    yield return null;
                }
            }
        }

        IEnumerator ChaseEndSequence()
        {
            // Brief relief effect
            yield return new WaitForSeconds(0.5f);
            
            // But then... ambient unease returns
            TriggerGlitch(0.1f);
        }

        IEnumerator CaughtSequence()
        {
            // MAXIMUM TERROR - Brandon has grabbed you
            currentFearLevel = 1f;
            isShaking = true;
            
            if (jumpScareSound) jumpScareSound.Play();
            
            // Kill all ambient audio for impact
            if (ambientDrone) ambientDrone.volume = 0f;
            
            // Violent shake phase - Brandon's grip
            float elapsed = 0f;
            float grabDuration = 0.4f;
            
            while (elapsed < grabDuration)
            {
                float t = elapsed / grabDuration;
                
                // Violent directional shake - like being grabbed and pulled
                if (mainCamera)
                {
                    float grabIntensity = maxShakeIntensity * 5f * (1f - t * 0.3f);
                    Vector3 shake = new Vector3(
                        Mathf.Sin(elapsed * 80f) * grabIntensity,
                        Mathf.Cos(elapsed * 60f) * grabIntensity * 0.7f,
                        Random.Range(-1f, 1f) * grabIntensity * 0.3f
                    );
                    mainCamera.transform.localPosition = originalCameraPosition + shake;
                    mainCamera.transform.localRotation = originalCameraRotation * 
                        Quaternion.Euler(shake.y * 15f, shake.x * 10f, shake.x * 20f);
                }
                
                // Rapid glitch flashes
                SetOverlayAlpha(glitchOverlay, Random.value > 0.5f ? 0.6f : 0f);
                SetOverlayAlpha(bloodOverlay, 0.3f + Random.value * 0.3f);
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Sustained terror phase
            elapsed = 0f;
            float terrorDuration = 1.5f;
            
            while (elapsed < terrorDuration)
            {
                float t = elapsed / terrorDuration;
                float intensity = 1f - Mathf.Pow(t, 0.4f);
                
                if (mainCamera)
                {
                    Vector3 shake = Random.insideUnitSphere * maxShakeIntensity * intensity * 3f;
                    mainCamera.transform.localPosition = originalCameraPosition + shake;
                }
                
                SetOverlayAlpha(bloodOverlay, intensity * 0.6f);
                
                // Glitch bursts
                if (Random.value < 0.4f) TriggerGlitch(0.08f);
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            isShaking = false;
            SetOverlayAlpha(glitchOverlay, 0f);
        }
        
        /// <summary>
        /// Trigger an intense grab shake - called when Brandon catches the player.
        /// </summary>
        public void TriggerGrabShake(float intensity = 1f)
        {
            StartCoroutine(GrabShakeSequence(intensity));
        }
        
        IEnumerator GrabShakeSequence(float intensity)
        {
            isShaking = true;
            float elapsed = 0f;
            float duration = 0.6f;
            
            while (elapsed < duration)
            {
                float t = elapsed / duration;
                float power = intensity * (1f - t) * maxShakeIntensity * 4f;
                
                if (mainCamera)
                {
                    Vector3 shake = new Vector3(
                        Mathf.Sin(elapsed * 100f) * power,
                        Mathf.Cos(elapsed * 80f) * power * 0.6f,
                        0f
                    );
                    mainCamera.transform.localPosition = originalCameraPosition + shake;
                }
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            isShaking = false;
        }

        #endregion

        #region Glitch System

        IEnumerator AmbientGlitchLoop()
        {
            while (true)
            {
                float waitTime = Random.Range(8f, 20f);
                
                // More frequent glitches at higher fear
                if (currentFearLevel > 0.5f)
                    waitTime *= (1f - currentFearLevel * 0.5f);
                
                yield return new WaitForSeconds(waitTime);
                
                // Random chance scales with fear
                if (Random.value < glitchChance + currentFearLevel * 0.2f)
                    TriggerGlitch(Random.Range(0.05f, 0.2f));
            }
        }

        IEnumerator StaticFlickerLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(5f, 15f));
                
                if (currentFearLevel > 0.3f && staticOverlay)
                {
                    // Brief static burst
                    SetOverlayAlpha(staticOverlay, maxStaticAlpha * 0.5f);
                    yield return new WaitForSeconds(0.08f);
                    SetOverlayAlpha(staticOverlay, 0f);
                }
            }
        }

        public void TriggerGlitch(float duration = -1f)
        {
            if (duration < 0) duration = glitchDuration;
            
            isGlitching = true;
            glitchTimer = duration;
        }

        public void TriggerJumpScare()
        {
            currentFearLevel = 1f;
            isShaking = true;
            TriggerGlitch(0.5f);
            
            if (jumpScareSound) jumpScareSound.Play();
            
            StartCoroutine(JumpScareSequence());
        }

        IEnumerator JumpScareSequence()
        {
            yield return new WaitForSeconds(0.7f);
            isShaking = false;
        }

        #endregion

        #region Utilities

        void SetOverlayAlpha(Image overlay, float alpha)
        {
            if (!overlay) return;
            var c = overlay.color;
            c.a = alpha;
            overlay.color = c;
        }

        #endregion

        void OnDestroy()
        {
            if (!brandon) return;
            
            brandon.OnChaseStarted -= OnChaseStarted;
            brandon.OnChaseLost -= OnChaseLost;
            brandon.OnPlayerCaught -= OnPlayerCaught;
        }

        #region Lighting Integration

        /// <summary>
        /// Synchronize fear level with lighting system for dramatic effect.
        /// </summary>
        public void SyncWithLighting()
        {
            var lightManager = HorrorLightingManager.Instance;
            if (!lightManager) return;

            // Adjust global brightness based on fear
            float fearBrightness = Mathf.Lerp(0.4f, 0.15f, currentFearLevel);
            lightManager.SetGlobalBrightness(fearBrightness);
        }

        /// <summary>
        /// Trigger a coordinated fear response across effects and lighting.
        /// </summary>
        public void TriggerFearPulse(float intensity = 1f)
        {
            currentFearLevel = Mathf.Min(1f, currentFearLevel + intensity * 0.3f);
            TriggerGlitch(0.2f);
            
            var lightManager = HorrorLightingManager.Instance;
            if (lightManager)
            {
                lightManager.PulseLighting(
                    new Color(0.3f, 0.05f, 0.05f), 
                    intensity * 1.5f, 
                    0.25f
                );
            }
        }

        /// <summary>
        /// Create a blackout moment for maximum terror.
        /// </summary>
        public void TriggerBlackout(float duration = 1.5f)
        {
            StartCoroutine(BlackoutSequence(duration));
        }

        IEnumerator BlackoutSequence(float duration)
        {
            var lightManager = HorrorLightingManager.Instance;
            
            // Kill all lights
            lightManager?.KillAllLights(duration);
            
            // Max fear effects
            float originalFear = currentFearLevel;
            currentFearLevel = 1f;
            isShaking = true;
            
            // Intense static
            if (staticOverlay) SetOverlayAlpha(staticOverlay, maxStaticAlpha);
            
            yield return new WaitForSeconds(duration * 0.8f);
            
            // Strobe return
            lightManager?.StrobeLighting(3, 0.15f);
            TriggerGlitch(0.3f);
            
            yield return new WaitForSeconds(duration * 0.2f);
            
            // Gradual recovery
            isShaking = false;
            currentFearLevel = originalFear;
        }

        #endregion
    }
}
