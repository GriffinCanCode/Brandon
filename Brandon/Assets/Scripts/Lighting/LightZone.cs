using UnityEngine;
using System.Collections.Generic;

namespace Brandon.Lighting
{
    /// <summary>
    /// Defines a lighting zone with custom ambient, brightness, and attached lights.
    /// Use for safe havens, danger areas, or atmospheric transitions.
    /// </summary>
    public class LightZone : MonoBehaviour
    {
        [Header("Zone Settings")]
        public float radius = 10f;
        public bool isActive = true;
        public bool isSafeZone;
        public int priority;

        [Header("Lighting")]
        public Color ambientColor = new(0.1f, 0.12f, 0.18f);
        [Range(0f, 3f)] public float brightnessModifier = 1f;
        [Range(0f, 2f)] public float lightIntensityMultiplier = 1f;

        [Header("Zone Lights")]
        public List<Light> zoneLights = new();
        [SerializeField] private bool autoCreateZoneLight = true;
        [SerializeField] private Color zonePointLightColor = new(0.5f, 0.55f, 0.7f);
        [SerializeField] private float zonePointLightIntensity = 1.5f;

        [Header("Fog Override")]
        public bool overrideFog;
        public Color fogColor = new(0.04f, 0.05f, 0.08f);
        [Range(0f, 0.1f)] public float fogDensity = 0.01f;

        [Header("Audio (Optional)")]
        public AudioClip zoneAmbience;
        [Range(0f, 1f)] public float ambienceVolume = 0.3f;

        private AudioSource ambienceSource;
        private bool playerInZone;

        void Start()
        {
            HorrorLightingManager.Instance?.RegisterZone(this);
            SetupAmbience();
            
            // Auto-create zone center light for better visibility
            if (autoCreateZoneLight && isSafeZone)
            {
                CreateZoneCenterLight();
            }
            
            // Initially disable zone-specific lights (they activate on enter)
            foreach (var light in zoneLights)
                if (light) light.enabled = false;
        }

        void CreateZoneCenterLight()
        {
            var lightObj = new GameObject("ZoneCenterLight");
            lightObj.transform.SetParent(transform);
            lightObj.transform.localPosition = Vector3.up * 5f;
            
            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = zonePointLightColor;
            light.intensity = zonePointLightIntensity * brightnessModifier;
            light.range = radius * 0.8f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.5f;
            
            zoneLights.Add(light);
        }

        void SetupAmbience()
        {
            if (!zoneAmbience) return;
            
            ambienceSource = gameObject.AddComponent<AudioSource>();
            ambienceSource.clip = zoneAmbience;
            ambienceSource.loop = true;
            ambienceSource.spatialBlend = 1f;
            ambienceSource.maxDistance = radius;
            ambienceSource.rolloffMode = AudioRolloffMode.Linear;
            ambienceSource.volume = 0f;
            ambienceSource.Play();
        }

        void Update()
        {
            if (!ambienceSource) return;
            
            float targetVol = playerInZone ? ambienceVolume : 0f;
            ambienceSource.volume = Mathf.Lerp(ambienceSource.volume, targetVol, Time.deltaTime * 2f);
        }

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            playerInZone = true;
            
            foreach (var light in zoneLights)
                if (light) light.enabled = true;
        }

        void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            playerInZone = false;
            
            foreach (var light in zoneLights)
                if (light) light.enabled = false;
        }

        void OnDestroy() => HorrorLightingManager.Instance?.UnregisterZone(this);

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Gizmos.color = isSafeZone 
                ? new Color(0f, 1f, 0.5f, 0.15f) 
                : new Color(1f, 0.2f, 0.1f, 0.15f);
            Gizmos.DrawSphere(transform.position, radius);
            
            Gizmos.color = isSafeZone 
                ? new Color(0f, 1f, 0.5f, 0.5f) 
                : new Color(1f, 0.2f, 0.1f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }

        void OnDrawGizmosSelected()
        {
            UnityEditor.Handles.color = ambientColor;
            UnityEditor.Handles.Label(transform.position + Vector3.up * 2f, 
                $"Zone: {name}\n" +
                $"Safe: {isSafeZone}\n" +
                $"Brightness: {brightnessModifier:F2}");
        }
#endif
    }
}
