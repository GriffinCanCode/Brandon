using UnityEngine;

namespace Brandon.Lighting
{
    /// <summary>
    /// Creates dramatic point lights that react to player proximity and fear.
    /// Use as lanterns, candles, or mysterious light sources in the forest.
    /// </summary>
    public class DramaticLightProbe : MonoBehaviour
    {
        public enum LightBehavior { Static, Proximity, Reactive, Breathing, Ominous }

        [Header("Light Setup")]
        [SerializeField] private Light targetLight;
        [SerializeField] private LightBehavior behavior = LightBehavior.Proximity;
        [SerializeField] private Color baseColor = new(0.6f, 0.7f, 0.95f);
        [SerializeField] private float baseIntensity = 2f;
        [SerializeField] private float baseRange = 15f;

        [Header("Proximity Settings")]
        [SerializeField] private float activationDistance = 20f;
        [SerializeField] private float fadeDistance = 8f;
        [SerializeField] private AnimationCurve proximityCurve;

        [Header("Fear Response")]
        [SerializeField] private bool reactsToFear = true;
        [SerializeField] private Color fearColor = new(0.8f, 0.3f, 0.2f);
        [SerializeField] private float fearIntensityMod = 0.5f;

        [Header("Animation")]
        [SerializeField] private float breathSpeed = 1f;
        [SerializeField] private float breathIntensity = 0.2f;
        [SerializeField] private float flickerChance = 0.02f;

        [Header("Ominous Settings")]
        [SerializeField] private bool tracksPlayer;
        [SerializeField] private float trackSpeed = 2f;

        // Runtime
        private Transform playerTransform;
        private float currentIntensity;
        private float targetIntensity;
        private Color currentColor;
        private float breathTimer;
        private float flickerTimer;
        private bool isFlickering;

        void Start()
        {
            targetLight ??= GetComponent<Light>();
            playerTransform = GameObject.FindGameObjectWithTag("Player")?.transform;
            
            InitializeProximityCurve();
            
            if (targetLight)
            {
                targetLight.color = baseColor;
                targetLight.intensity = behavior == LightBehavior.Proximity ? 0f : baseIntensity;
                targetLight.range = baseRange;
                currentIntensity = targetLight.intensity;
                currentColor = baseColor;
            }
        }

        void InitializeProximityCurve()
        {
            if (proximityCurve != null && proximityCurve.length > 0) return;
            
            proximityCurve = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.5f, 0.8f),
                new Keyframe(1f, 0f)
            );
        }

        void Update()
        {
            if (!targetLight || !playerTransform) return;

            float dist = Vector3.Distance(transform.position, playerTransform.position);
            float fearLevel = HorrorLightingManager.Instance?.GetGlobalBrightness() ?? 0f;

            switch (behavior)
            {
                case LightBehavior.Proximity:
                    UpdateProximity(dist);
                    break;
                case LightBehavior.Reactive:
                    UpdateReactive(dist, fearLevel);
                    break;
                case LightBehavior.Breathing:
                    UpdateBreathing();
                    break;
                case LightBehavior.Ominous:
                    UpdateOminous(dist, fearLevel);
                    break;
            }

            if (reactsToFear) ApplyFearResponse(fearLevel);
            HandleFlicker();
            ApplyLightValues();

            if (tracksPlayer) TrackPlayer();
        }

        void UpdateProximity(float distance)
        {
            float t = Mathf.Clamp01((activationDistance - distance) / fadeDistance);
            targetIntensity = proximityCurve.Evaluate(1f - t) * baseIntensity;
        }

        void UpdateReactive(float distance, float fearLevel)
        {
            // Dims when player is far, brightens dramatically when close
            float proximityFactor = Mathf.Clamp01(1f - distance / activationDistance);
            float reactivity = proximityFactor * (1f + fearLevel);
            targetIntensity = baseIntensity * Mathf.Lerp(0.2f, 1.5f, reactivity);
        }

        void UpdateBreathing()
        {
            breathTimer += Time.deltaTime * breathSpeed;
            float breath = (Mathf.Sin(breathTimer * Mathf.PI * 2f) + 1f) * 0.5f;
            targetIntensity = baseIntensity * (1f - breathIntensity + breath * breathIntensity);
        }

        void UpdateOminous(float distance, float fearLevel)
        {
            // Grows stronger as fear increases, pulses menacingly
            float pulseSpeed = 1f + fearLevel * 2f;
            float pulse = Mathf.Sin(Time.time * pulseSpeed) * 0.3f;
            
            float fearBoost = 1f + fearLevel * 0.5f;
            targetIntensity = baseIntensity * fearBoost + pulse;
            
            // Color shifts more red with fear
            currentColor = Color.Lerp(baseColor, fearColor, fearLevel);
        }

        void ApplyFearResponse(float fearLevel)
        {
            // Reduce light during fear (darkness encroaches)
            targetIntensity *= Mathf.Lerp(1f, fearIntensityMod, fearLevel * 0.5f);
            
            // Shift color toward fear tint
            currentColor = Color.Lerp(baseColor, fearColor, fearLevel * 0.3f);
        }

        void HandleFlicker()
        {
            if (isFlickering)
            {
                flickerTimer -= Time.deltaTime;
                if (flickerTimer <= 0f)
                {
                    isFlickering = false;
                    targetLight.enabled = true;
                }
                return;
            }

            if (Random.value < flickerChance * Time.deltaTime)
            {
                isFlickering = true;
                flickerTimer = Random.Range(0.05f, 0.15f);
                targetLight.enabled = false;
            }
        }

        void ApplyLightValues()
        {
            currentIntensity = Mathf.Lerp(currentIntensity, targetIntensity, Time.deltaTime * 5f);
            targetLight.intensity = currentIntensity;
            targetLight.color = Color.Lerp(targetLight.color, currentColor, Time.deltaTime * 3f);
        }

        void TrackPlayer()
        {
            if (!playerTransform) return;
            
            Vector3 dir = (playerTransform.position - transform.position).normalized;
            Quaternion targetRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * trackSpeed);
        }

        #region Public API

        public void SetBehavior(LightBehavior newBehavior) => behavior = newBehavior;
        
        public void Pulse(float intensity = 2f, float duration = 0.3f) =>
            StartCoroutine(PulseSequence(intensity, duration));

        System.Collections.IEnumerator PulseSequence(float intensity, float duration)
        {
            float originalIntensity = baseIntensity;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                float t = elapsed / duration;
                float curve = Mathf.Sin(t * Mathf.PI);
                targetIntensity = originalIntensity * Mathf.Lerp(1f, intensity, curve);
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            targetIntensity = originalIntensity;
        }

        public void ForceOff() => targetLight.enabled = false;
        public void ForceOn() => targetLight.enabled = true;

        #endregion

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0.3f);
            Gizmos.DrawWireSphere(transform.position, activationDistance);
            Gizmos.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0.6f);
            Gizmos.DrawWireSphere(transform.position, fadeDistance);
        }
#endif
    }
}
