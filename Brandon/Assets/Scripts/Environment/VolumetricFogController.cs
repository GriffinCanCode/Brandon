using UnityEngine;

namespace Brandon.Environment
{
    /// <summary>
    /// Creepy volumetric fog system using layered particle effects.
    /// Creates thick, animated ground fog with drifting wisps.
    /// </summary>
    public class VolumetricFogController : MonoBehaviour
    {
        [Header("Ground Fog Settings")]
        [SerializeField] private Color fogColor = new(0.02f, 0.02f, 0.03f, 0.4f);
        [SerializeField] private float fogHeight = 2f;
        [SerializeField] private float fogDensity = 0.5f;
        [SerializeField] private Vector2 fogAreaSize = new(100f, 100f);
        
        [Header("Animation")]
        [SerializeField] private float driftSpeed = 0.3f;
        [SerializeField] private float swayAmount = 0.5f;
        [SerializeField] private float pulseIntensity = 0.2f;
        
        [Header("Layering")]
        [SerializeField, Range(1, 5)] private int fogLayers = 3;
        [SerializeField] private float layerSpacing = 0.5f;
        
        [Header("Global Fog Enhancement")]
        [SerializeField] private bool enhanceGlobalFog = true;
        [SerializeField] private Color globalFogColor = new(0.03f, 0.03f, 0.05f);
        [SerializeField] private float globalFogDensity = 0.04f;

        private ParticleSystem[] fogParticleSystems;
        private Material fogMaterial;
        
        void Start()
        {
            if (enhanceGlobalFog) SetupGlobalFog();
            CreateFogLayers();
        }

        void SetupGlobalFog()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = globalFogColor;
            RenderSettings.fogDensity = globalFogDensity;
            RenderSettings.ambientLight = globalFogColor * 0.3f;
        }

        void CreateFogLayers()
        {
            fogParticleSystems = new ParticleSystem[fogLayers];
            
            for (int i = 0; i < fogLayers; i++)
            {
                var fogObj = new GameObject($"FogLayer_{i}");
                fogObj.transform.SetParent(transform);
                fogObj.transform.localPosition = Vector3.up * (i * layerSpacing);
                
                var ps = fogObj.AddComponent<ParticleSystem>();
                ConfigureFogParticles(ps, i);
                fogParticleSystems[i] = ps;
            }
        }

        void ConfigureFogParticles(ParticleSystem ps, int layerIndex)
        {
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = 15f + layerIndex * 2f;
            main.startSpeed = driftSpeed * (1f - layerIndex * 0.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(8f, 15f + layerIndex * 3f);
            main.startColor = fogColor;
            main.maxParticles = Mathf.RoundToInt(200 * fogDensity);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.01f; // Slight upward drift
            
            var emission = ps.emission;
            emission.rateOverTime = 15f * fogDensity * (1f + layerIndex * 0.3f);
            
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(fogAreaSize.x, 0.5f, fogAreaSize.y);
            shape.position = Vector3.up * (fogHeight * 0.5f);
            
            var velocityOverLifetime = ps.velocityOverLifetime;
            velocityOverLifetime.enabled = true;
            velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(-swayAmount, swayAmount);
            velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(-swayAmount * 0.5f, swayAmount * 0.5f);
            
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.5f + layerIndex * 0.2f;
            noise.frequency = 0.3f;
            noise.scrollSpeed = 0.1f;
            noise.damping = true;
            
            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 0.5f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[] {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.6f + pulseIntensity, 0.3f),
                    new GradientAlphaKey(0.4f, 0.7f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            colorOverLifetime.color = gradient;
            
            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            var sizeCurve = new AnimationCurve();
            sizeCurve.AddKey(0f, 0.3f);
            sizeCurve.AddKey(0.2f, 0.8f);
            sizeCurve.AddKey(0.5f, 1f);
            sizeCurve.AddKey(1f, 0.7f);
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);
            
            // Renderer setup
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.material = GetOrCreateFogMaterial();
            renderer.sortingOrder = -100 + layerIndex;
            renderer.minParticleSize = 0.01f;
            renderer.maxParticleSize = 2f;
        }

        Material GetOrCreateFogMaterial()
        {
            if (fogMaterial) return fogMaterial;
            
            // Use additive soft particle shader for fog
            fogMaterial = new Material(Shader.Find("Particles/Standard Unlit"))
            {
                name = "VolumetricFogMaterial"
            };
            fogMaterial.SetColor("_Color", Color.white);
            fogMaterial.SetFloat("_Mode", 2); // Fade mode
            fogMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            fogMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            fogMaterial.SetInt("_ZWrite", 0);
            fogMaterial.EnableKeyword("_ALPHABLEND_ON");
            fogMaterial.renderQueue = 3000;
            
            return fogMaterial;
        }

        /// <summary>
        /// Dynamically adjust fog intensity for gameplay events.
        /// </summary>
        public void SetFogIntensity(float intensity)
        {
            fogDensity = Mathf.Clamp01(intensity);
            
            foreach (var ps in fogParticleSystems)
            {
                if (!ps) continue;
                var main = ps.main;
                main.startColor = new Color(fogColor.r, fogColor.g, fogColor.b, fogColor.a * intensity);
            }
            
            if (enhanceGlobalFog)
                RenderSettings.fogDensity = globalFogDensity * intensity;
        }

        /// <summary>
        /// Create a localized fog burst for dramatic moments.
        /// </summary>
        public void CreateFogBurst(Vector3 position, float radius = 5f, int particleCount = 50)
        {
            if (fogParticleSystems == null || fogParticleSystems.Length == 0) return;
            
            var emitParams = new ParticleSystem.EmitParams
            {
                position = position,
                startSize = radius,
                startLifetime = 8f,
                startColor = new Color(fogColor.r, fogColor.g, fogColor.b, fogColor.a * 1.5f)
            };
            
            fogParticleSystems[0].Emit(emitParams, particleCount);
        }

        void OnValidate()
        {
            if (!Application.isPlaying) return;
            
            if (enhanceGlobalFog) SetupGlobalFog();
            
            // Update existing particles
            if (fogParticleSystems == null) return;
            foreach (var ps in fogParticleSystems)
            {
                if (!ps) continue;
                var main = ps.main;
                main.startColor = fogColor;
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.5f, 0.5f, 1f, 0.3f);
            Gizmos.DrawCube(transform.position + Vector3.up * (fogHeight * 0.5f), 
                new Vector3(fogAreaSize.x, fogHeight, fogAreaSize.y));
        }
    }
}
