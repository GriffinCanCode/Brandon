using UnityEngine;
using System.Collections.Generic;

namespace Brandon.Lighting
{
    /// <summary>
    /// Auto-generates nuanced forest lighting with pools of light and darkness.
    /// Creates dramatic contrast between moonlit clearings and shadowy depths.
    /// </summary>
    public class ForestLightingSetup : MonoBehaviour
    {
        [Header("Generation Settings")]
        [SerializeField] private Vector2 areaSize = new(100f, 100f);
        [SerializeField] private int lightPoolCount = 12;
        [SerializeField] private float minSpacing = 15f;
        [SerializeField] private bool generateOnStart = true;

        [Header("Moonbeam Pools (Bright Areas)")]
        [SerializeField] private int moonbeamCount = 4;
        [SerializeField] private Color moonbeamColor = new(0.5f, 0.6f, 0.9f);
        [SerializeField] private float moonbeamIntensity = 2f;
        [SerializeField] private float moonbeamRange = 12f;

        [Header("Ambient Glow (Medium Brightness)")]
        [SerializeField] private int ambientGlowCount = 5;
        [SerializeField] private Color ambientGlowColor = new(0.3f, 0.35f, 0.5f);
        [SerializeField] private float ambientGlowIntensity = 1.2f;
        [SerializeField] private float ambientGlowRange = 8f;

        [Header("Eerie Accent Lights")]
        [SerializeField] private int accentLightCount = 3;
        [SerializeField] private Color accentColor = new(0.4f, 0.2f, 0.5f);
        [SerializeField] private float accentIntensity = 0.8f;
        [SerializeField] private float accentRange = 6f;

        [Header("Ground Bounce Fill")]
        [SerializeField] private bool addGroundFill = true;
        [SerializeField] private Color groundFillColor = new(0.15f, 0.18f, 0.25f);
        [SerializeField] private float groundFillIntensity = 0.5f;

        private List<Light> generatedLights = new();
        private Transform lightContainer;

        void Start()
        {
            if (generateOnStart) GenerateLighting();
        }

        [ContextMenu("Generate Forest Lighting")]
        public void GenerateLighting()
        {
            ClearGeneratedLights();
            CreateLightContainer();
            
            var positions = GeneratePositions(lightPoolCount);
            int posIndex = 0;

            // Create moonbeam pools (brightest, largest)
            for (int i = 0; i < moonbeamCount && posIndex < positions.Count; i++, posIndex++)
            {
                CreateMoonbeamLight(positions[posIndex]);
            }

            // Create ambient glow lights (medium)
            for (int i = 0; i < ambientGlowCount && posIndex < positions.Count; i++, posIndex++)
            {
                CreateAmbientGlowLight(positions[posIndex]);
            }

            // Create accent lights (colored, mysterious)
            for (int i = 0; i < accentLightCount && posIndex < positions.Count; i++, posIndex++)
            {
                CreateAccentLight(positions[posIndex]);
            }

            // Add ground bounce fill
            if (addGroundFill)
            {
                CreateGroundFillLight();
            }

            Debug.Log($"[ForestLighting] Generated {generatedLights.Count} lights");
        }

        void CreateLightContainer()
        {
            var existing = transform.Find("GeneratedLights");
            if (existing) DestroyImmediate(existing.gameObject);

            var container = new GameObject("GeneratedLights");
            container.transform.SetParent(transform);
            container.transform.localPosition = Vector3.zero;
            lightContainer = container.transform;
        }

        List<Vector3> GeneratePositions(int count)
        {
            var positions = new List<Vector3>();
            int attempts = 0;
            int maxAttempts = count * 20;

            while (positions.Count < count && attempts < maxAttempts)
            {
                attempts++;
                Vector3 candidate = new Vector3(
                    Random.Range(-areaSize.x * 0.5f, areaSize.x * 0.5f),
                    Random.Range(3f, 8f),
                    Random.Range(-areaSize.y * 0.5f, areaSize.y * 0.5f)
                );

                bool valid = true;
                foreach (var pos in positions)
                {
                    if (Vector3.Distance(candidate, pos) < minSpacing)
                    {
                        valid = false;
                        break;
                    }
                }

                if (valid) positions.Add(candidate + transform.position);
            }

            return positions;
        }

        void CreateMoonbeamLight(Vector3 position)
        {
            var go = new GameObject("Moonbeam");
            go.transform.SetParent(lightContainer);
            go.transform.position = position;

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = moonbeamColor * Random.Range(0.9f, 1.1f);
            light.intensity = moonbeamIntensity * Random.Range(0.85f, 1.15f);
            light.range = moonbeamRange * Random.Range(0.9f, 1.2f);
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.6f;

            // Add subtle flicker
            var flicker = go.AddComponent<FlickerLight>();
            flicker.SetMode(FlickerLight.FlickerMode.Candle);
            flicker.SetIntensity(0.15f);

            generatedLights.Add(light);
        }

        void CreateAmbientGlowLight(Vector3 position)
        {
            var go = new GameObject("AmbientGlow");
            go.transform.SetParent(lightContainer);
            go.transform.position = position;

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = ambientGlowColor * Random.Range(0.9f, 1.1f);
            light.intensity = ambientGlowIntensity * Random.Range(0.8f, 1.2f);
            light.range = ambientGlowRange * Random.Range(0.85f, 1.15f);
            light.shadows = LightShadows.None;

            // Breathing effect
            var flicker = go.AddComponent<FlickerLight>();
            flicker.SetMode(FlickerLight.FlickerMode.Pulse);
            flicker.SetIntensity(0.1f);

            generatedLights.Add(light);
        }

        void CreateAccentLight(Vector3 position)
        {
            var go = new GameObject("AccentLight");
            go.transform.SetParent(lightContainer);
            go.transform.position = position;

            // Vary accent colors for visual interest
            Color[] accentVariants = {
                accentColor,
                new Color(0.3f, 0.4f, 0.5f),
                new Color(0.5f, 0.3f, 0.4f),
                new Color(0.25f, 0.35f, 0.45f)
            };

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = accentVariants[Random.Range(0, accentVariants.Length)];
            light.intensity = accentIntensity * Random.Range(0.7f, 1.3f);
            light.range = accentRange * Random.Range(0.8f, 1.2f);
            light.shadows = LightShadows.None;

            // Eerie flicker
            var flicker = go.AddComponent<FlickerLight>();
            flicker.SetMode(FlickerLight.FlickerMode.Random);
            flicker.SetIntensity(0.25f);

            generatedLights.Add(light);
        }

        void CreateGroundFillLight()
        {
            var go = new GameObject("GroundFill");
            go.transform.SetParent(lightContainer);
            go.transform.position = transform.position + Vector3.up * 0.5f;

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = groundFillColor;
            light.intensity = groundFillIntensity;
            light.range = areaSize.magnitude * 0.6f;
            light.shadows = LightShadows.None;

            generatedLights.Add(light);
        }

        [ContextMenu("Clear Generated Lights")]
        public void ClearGeneratedLights()
        {
            generatedLights.Clear();
            var existing = transform.Find("GeneratedLights");
            if (existing)
            {
                if (Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.5f, 0.6f, 0.9f, 0.2f);
            Gizmos.DrawCube(transform.position, new Vector3(areaSize.x, 10f, areaSize.y));
            Gizmos.color = new Color(0.5f, 0.6f, 0.9f, 0.5f);
            Gizmos.DrawWireCube(transform.position, new Vector3(areaSize.x, 10f, areaSize.y));
        }
#endif
    }
}
