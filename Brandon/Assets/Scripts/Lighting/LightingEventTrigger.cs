using UnityEngine;
using UnityEngine.Events;

namespace Brandon.Lighting
{
    /// <summary>
    /// Triggers dramatic lighting events when player enters/exits areas.
    /// Use for jump scares, reveals, and atmospheric transitions.
    /// </summary>
    public class LightingEventTrigger : MonoBehaviour
    {
        public enum TriggerEvent { Enter, Exit, Stay, LookAt }

        [Header("Trigger Settings")]
        [SerializeField] private TriggerEvent triggerOn = TriggerEvent.Enter;
        [SerializeField] private bool oneShot = true;
        [SerializeField] private float cooldown = 1f;
        [SerializeField] private float stayDuration = 2f;

        [Header("Lighting Effects")]
        [SerializeField] private bool killLights;
        [SerializeField] private float killDuration = 1f;
        [Space]
        [SerializeField] private bool pulseLights;
        [SerializeField] private Color pulseColor = Color.red;
        [SerializeField] private float pulseIntensity = 2f;
        [SerializeField] private float pulseDuration = 0.3f;
        [Space]
        [SerializeField] private bool strobeLights;
        [SerializeField] private int strobeFlashes = 5;
        [SerializeField] private float strobeInterval = 0.1f;
        [Space]
        [SerializeField] private bool setBrightness;
        [SerializeField, Range(0f, 1f)] private float targetBrightness = 0.2f;

        [Header("Local Lights")]
        [SerializeField] private Light[] affectedLights;
        [SerializeField] private bool toggleLights;
        [SerializeField] private bool enableOnTrigger = true;

        [Header("Flicker Lights")]
        [SerializeField] private FlickerLight[] flickerTargets;
        [SerializeField] private FlickerLight.FlickerMode triggerFlickerMode = FlickerLight.FlickerMode.Electrical;

        [Header("Events")]
        [SerializeField] private UnityEvent onTriggered;
        [SerializeField] private UnityEvent onReset;

        // State
        private bool hasTriggered;
        private float cooldownTimer;
        private float stayTimer;
        private bool playerInside;
        private float[] originalIntensities;

        void Start()
        {
            // Cache original light intensities
            if (affectedLights != null && affectedLights.Length > 0)
            {
                originalIntensities = new float[affectedLights.Length];
                for (int i = 0; i < affectedLights.Length; i++)
                    if (affectedLights[i]) originalIntensities[i] = affectedLights[i].intensity;
            }
        }

        void Update()
        {
            cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);

            if (triggerOn == TriggerEvent.Stay && playerInside)
            {
                stayTimer += Time.deltaTime;
                if (stayTimer >= stayDuration) ExecuteTrigger();
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            playerInside = true;
            stayTimer = 0f;
            if (triggerOn == TriggerEvent.Enter) ExecuteTrigger();
        }

        void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            playerInside = false;
            if (triggerOn == TriggerEvent.Exit) ExecuteTrigger();
        }

        void ExecuteTrigger()
        {
            if (oneShot && hasTriggered) return;
            if (cooldownTimer > 0f) return;

            hasTriggered = true;
            cooldownTimer = cooldown;

            // Execute lighting effects
            var lightManager = HorrorLightingManager.Instance;

            if (killLights && lightManager) lightManager.KillAllLights(killDuration);
            if (pulseLights && lightManager) lightManager.PulseLighting(pulseColor, pulseIntensity, pulseDuration);
            if (strobeLights && lightManager) lightManager.StrobeLighting(strobeFlashes, strobeInterval);
            if (setBrightness && lightManager) lightManager.SetGlobalBrightness(targetBrightness);

            // Affect local lights
            if (toggleLights && affectedLights != null)
            {
                foreach (var light in affectedLights)
                    if (light) light.enabled = enableOnTrigger;
            }

            // Trigger flicker modes
            if (flickerTargets != null)
            {
                foreach (var flicker in flickerTargets)
                {
                    if (!flicker) continue;
                    flicker.SetMode(triggerFlickerMode);
                    flicker.TriggerBurst();
                }
            }

            onTriggered?.Invoke();
        }

        public void ResetTrigger()
        {
            hasTriggered = false;
            stayTimer = 0f;

            // Restore original light states
            if (affectedLights != null && originalIntensities != null)
            {
                for (int i = 0; i < affectedLights.Length && i < originalIntensities.Length; i++)
                {
                    if (affectedLights[i])
                    {
                        affectedLights[i].enabled = !enableOnTrigger;
                        affectedLights[i].intensity = originalIntensities[i];
                    }
                }
            }

            onReset?.Invoke();
        }

        public void ManualTrigger() => ExecuteTrigger();

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            var col = GetComponent<Collider>();
            if (!col) return;

            Gizmos.color = hasTriggered 
                ? new Color(0.5f, 0.5f, 0.5f, 0.3f) 
                : new Color(1f, 0.8f, 0.2f, 0.3f);

            if (col is BoxCollider box)
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawCube(box.center, box.size);
                Gizmos.DrawWireCube(box.center, box.size);
            }
            else if (col is SphereCollider sphere)
            {
                Gizmos.DrawSphere(transform.position + sphere.center, sphere.radius);
                Gizmos.DrawWireSphere(transform.position + sphere.center, sphere.radius);
            }
        }
#endif
    }
}
