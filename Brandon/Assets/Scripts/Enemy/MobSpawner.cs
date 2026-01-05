using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

namespace Brandon.Enemy
{
    /// <summary>
    /// Spawns random wandering mobs with object pooling to minimize GC pressure.
    /// </summary>
    public class MobSpawner : MonoBehaviour
    {
        [Header("Spawn Settings")]
        [SerializeField] private int maxMobs = 15;
        [SerializeField] private float spawnInterval = 8f;
        [SerializeField] private float minSpawnDistance = 15f;
        [SerializeField] private float maxSpawnDistance = 35f;
        [SerializeField] private float spawnRadius = 50f;
        
        [Header("Prefabs")]
        [SerializeField] private GameObject[] mobPrefabs;
        [SerializeField] private bool useProceduralMobs = true;
        
        [Header("Spawn Weights")]
        [SerializeField, Range(0, 1)] private float crawlerWeight = 0.3f;
        [SerializeField, Range(0, 1)] private float lurkerWeight = 0.2f;
        [SerializeField, Range(0, 1)] private float shamblerWeight = 0.35f;
        [SerializeField, Range(0, 1)] private float shadowWeight = 0.15f;
        
        [Header("Visual Settings")]
        [SerializeField] private Color crawlerColor = new(0.2f, 0.15f, 0.1f);
        [SerializeField] private Color lurkerColor = new(0.1f, 0.1f, 0.15f);
        [SerializeField] private Color shamblerColor = new(0.15f, 0.08f, 0.08f);
        [SerializeField] private Color shadowColor = new(0.02f, 0.02f, 0.05f);
        
        [Header("Pool Settings")]
        [SerializeField] private int poolSizePerType = 5;

        private Transform player;
        private readonly List<WanderingMob> activeMobs = new();
        private readonly Dictionary<WanderingMob.MobType, Queue<WanderingMob>> pool = new();
        private float spawnTimer;
        private Transform mobParent;

        void Start()
        {
            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj) player = playerObj.transform;
            
            mobParent = new GameObject("SpawnedMobs").transform;
            mobParent.SetParent(transform);
            
            InitializePool();
            
            if (Environment.NavMeshBuilder.IsNavMeshReady)
                InitialSpawn();
            else
                Environment.NavMeshBuilder.OnNavMeshBuilt += OnNavMeshReady;
        }
        
        void InitializePool()
        {
            foreach (WanderingMob.MobType type in System.Enum.GetValues(typeof(WanderingMob.MobType)))
            {
                pool[type] = new Queue<WanderingMob>();
                for (int i = 0; i < poolSizePerType; i++)
                {
                    var mob = CreateMobInstance(type);
                    mob.gameObject.SetActive(false);
                    pool[type].Enqueue(mob);
                }
            }
            Debug.Log($"[MobSpawner] Pool initialized: {poolSizePerType * 4} mobs pre-allocated");
        }
        
        void OnNavMeshReady()
        {
            Environment.NavMeshBuilder.OnNavMeshBuilt -= OnNavMeshReady;
            InitialSpawn();
        }
        
        void InitialSpawn()
        {
            Debug.Log("[MobSpawner] NavMesh ready, spawning initial mobs...");
            for (int i = 0; i < maxMobs / 3; i++)
                TrySpawnMob();
        }

        void Update()
        {
            if (!player || !Environment.NavMeshBuilder.IsNavMeshReady) return;
            
            spawnTimer -= Time.deltaTime;
            
            if (spawnTimer <= 0f && activeMobs.Count < maxMobs)
            {
                TrySpawnMob();
                spawnTimer = spawnInterval + Random.Range(-2f, 4f);
            }
        }

        void TrySpawnMob()
        {
            Vector3? spawnPos = FindSpawnPosition();
            if (!spawnPos.HasValue) return;
            
            var type = GetRandomMobType();
            var mob = GetFromPool(type, spawnPos.Value);
            
            if (mob)
            {
                mob.OnReturnToPool += ReturnToPool;
                activeMobs.Add(mob);
            }
        }
        
        WanderingMob GetFromPool(WanderingMob.MobType type, Vector3 position)
        {
            WanderingMob mob;
            
            if (pool[type].Count > 0)
            {
                mob = pool[type].Dequeue();
            }
            else
            {
                // Pool exhausted - create new instance (rare case)
                mob = CreateMobInstance(type);
            }
            
            mob.gameObject.SetActive(true);
            mob.Activate(type, position);
            return mob;
        }
        
        void ReturnToPool(WanderingMob mob)
        {
            activeMobs.Remove(mob);
            mob.OnReturnToPool -= ReturnToPool;
            mob.gameObject.SetActive(false);
            pool[mob.Type].Enqueue(mob);
        }

        Vector3? FindSpawnPosition()
        {
            for (int i = 0; i < 15; i++)
            {
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float dist = Random.Range(minSpawnDistance, maxSpawnDistance);
                
                Vector3 offset = new(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                Vector3 targetPos = (player?.position ?? transform.position) + offset;
                
                if (NavMesh.SamplePosition(targetPos, out NavMeshHit hit, 15f, NavMesh.AllAreas))
                {
                    // Verify not in player's direct line of sight
                    if (player)
                    {
                        Vector3 dirToSpawn = (hit.position - player.position).normalized;
                        float angle2Player = Vector3.Angle(player.forward, dirToSpawn);
                        if (angle2Player < 45f) continue; // Too visible
                    }
                    return hit.position;
                }
            }
            return null;
        }

        WanderingMob.MobType GetRandomMobType()
        {
            float total = crawlerWeight + lurkerWeight + shamblerWeight + shadowWeight;
            float roll = Random.Range(0f, total);
            
            if (roll < crawlerWeight) return WanderingMob.MobType.Crawler;
            roll -= crawlerWeight;
            if (roll < lurkerWeight) return WanderingMob.MobType.Lurker;
            roll -= lurkerWeight;
            if (roll < shamblerWeight) return WanderingMob.MobType.Shambler;
            return WanderingMob.MobType.Shadow;
        }

        WanderingMob CreateMobInstance(WanderingMob.MobType type)
        {
            GameObject mobObj;
            
            if (mobPrefabs != null && mobPrefabs.Length > 0 && !useProceduralMobs)
            {
                int prefabIndex = (int)type % mobPrefabs.Length;
                mobObj = Instantiate(mobPrefabs[prefabIndex], Vector3.zero, Quaternion.identity, mobParent);
            }
            else
            {
                mobObj = CreateProceduralMob(type, Vector3.zero);
            }
            
            return mobObj.GetComponent<WanderingMob>() ?? mobObj.AddComponent<WanderingMob>();
        }

        GameObject CreateProceduralMob(WanderingMob.MobType type, Vector3 position)
        {
            var mobObj = new GameObject($"Mob_{type}");
            mobObj.transform.position = position;
            mobObj.transform.SetParent(mobParent);
            
            // Add NavMeshAgent
            var agent = mobObj.AddComponent<NavMeshAgent>();
            agent.radius = 0.4f;
            agent.height = 1.8f;
            agent.baseOffset = 0f;
            
            Color baseColor = type switch
            {
                WanderingMob.MobType.Crawler => crawlerColor,
                WanderingMob.MobType.Lurker => lurkerColor,
                WanderingMob.MobType.Shambler => shamblerColor,
                WanderingMob.MobType.Shadow => shadowColor,
                _ => Color.gray
            };
            
            switch (type)
            {
                case WanderingMob.MobType.Crawler:
                    CreateCrawlerModel(mobObj, baseColor);
                    break;
                case WanderingMob.MobType.Lurker:
                    CreateLurkerModel(mobObj, baseColor);
                    break;
                case WanderingMob.MobType.Shambler:
                    CreateShamblerModel(mobObj, baseColor);
                    break;
                case WanderingMob.MobType.Shadow:
                    CreateShadowModel(mobObj, baseColor);
                    break;
            }
            
            return mobObj;
        }

        void CreateCrawlerModel(GameObject parent, Color color)
        {
            // Low, spider-like creature
            var body = CreatePrimitive(parent, PrimitiveType.Capsule, new Vector3(0, 0.3f, 0), new Vector3(0.6f, 0.2f, 0.8f), color);
            body.transform.localRotation = Quaternion.Euler(90, 0, 0);
            
            // Multiple legs
            for (int i = 0; i < 6; i++)
            {
                float angle = (i / 6f) * 360f;
                Vector3 legPos = new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad) * 0.4f, 0.15f, Mathf.Cos(angle * Mathf.Deg2Rad) * 0.3f);
                var leg = CreatePrimitive(parent, PrimitiveType.Capsule, legPos, new Vector3(0.08f, 0.15f, 0.08f), color * 0.8f);
                leg.transform.localRotation = Quaternion.Euler(0, 0, (i % 2 == 0 ? 30 : -30));
            }
            
            // Glowing eyes - emissive red
            CreateGlowingEye(parent, new Vector3(-0.1f, 0.35f, 0.35f), 0.08f, Color.red);
            CreateGlowingEye(parent, new Vector3(0.1f, 0.35f, 0.35f), 0.08f, Color.red);
        }

        void CreateLurkerModel(GameObject parent, Color color)
        {
            // Tall, thin, watching figure
            var body = CreatePrimitive(parent, PrimitiveType.Capsule, new Vector3(0, 1.2f, 0), new Vector3(0.4f, 1f, 0.3f), color);
            
            // Long thin arms
            CreatePrimitive(parent, PrimitiveType.Capsule, new Vector3(-0.35f, 0.8f, 0), new Vector3(0.1f, 0.6f, 0.1f), color * 0.9f);
            CreatePrimitive(parent, PrimitiveType.Capsule, new Vector3(0.35f, 0.8f, 0), new Vector3(0.1f, 0.6f, 0.1f), color * 0.9f);
            
            // Small head
            CreatePrimitive(parent, PrimitiveType.Sphere, new Vector3(0, 2.3f, 0), new Vector3(0.3f, 0.35f, 0.3f), color * 1.1f);
            
            // Large glowing yellow eyes
            CreateGlowingEye(parent, new Vector3(-0.08f, 2.35f, 0.12f), 0.1f, new Color(1f, 0.9f, 0.2f));
            CreateGlowingEye(parent, new Vector3(0.08f, 2.35f, 0.12f), 0.1f, new Color(1f, 0.9f, 0.2f));
        }

        void CreateShamblerModel(GameObject parent, Color color)
        {
            // Hunched humanoid zombie-like
            var torso = CreatePrimitive(parent, PrimitiveType.Capsule, new Vector3(0, 1f, 0), new Vector3(0.5f, 0.6f, 0.4f), color);
            
            // Hunched back
            CreatePrimitive(parent, PrimitiveType.Sphere, new Vector3(0, 1.3f, -0.15f), new Vector3(0.45f, 0.4f, 0.4f), color * 0.95f);
            
            // Head drooping forward
            CreatePrimitive(parent, PrimitiveType.Sphere, new Vector3(0, 1.5f, 0.2f), new Vector3(0.3f, 0.32f, 0.3f), color * 1.1f);
            
            // Limp arms
            var leftArm = CreatePrimitive(parent, PrimitiveType.Capsule, new Vector3(-0.4f, 0.7f, 0.1f), new Vector3(0.12f, 0.4f, 0.12f), color * 0.9f);
            leftArm.transform.localRotation = Quaternion.Euler(15, 0, 20);
            var rightArm = CreatePrimitive(parent, PrimitiveType.Capsule, new Vector3(0.4f, 0.7f, 0.1f), new Vector3(0.12f, 0.4f, 0.12f), color * 0.9f);
            rightArm.transform.localRotation = Quaternion.Euler(15, 0, -20);
            
            // Legs
            CreatePrimitive(parent, PrimitiveType.Capsule, new Vector3(-0.15f, 0.35f, 0), new Vector3(0.15f, 0.35f, 0.15f), color * 0.85f);
            CreatePrimitive(parent, PrimitiveType.Capsule, new Vector3(0.15f, 0.35f, 0), new Vector3(0.15f, 0.35f, 0.15f), color * 0.85f);
            
            // Glowing pale green zombie eyes
            CreateGlowingEye(parent, new Vector3(-0.07f, 1.55f, 0.32f), 0.06f, new Color(0.5f, 1f, 0.3f));
            CreateGlowingEye(parent, new Vector3(0.07f, 1.55f, 0.32f), 0.06f, new Color(0.5f, 1f, 0.3f));
        }

        void CreateShadowModel(GameObject parent, Color color)
        {
            // Ethereal, wispy shadow figure
            var core = CreatePrimitive(parent, PrimitiveType.Sphere, new Vector3(0, 1f, 0), new Vector3(0.4f, 1.2f, 0.3f), color);
            
            // Wispy tendrils extending down
            for (int i = 0; i < 5; i++)
            {
                float angle = (i / 5f) * 360f * Mathf.Deg2Rad;
                Vector3 tendrilPos = new Vector3(Mathf.Sin(angle) * 0.2f, 0.3f, Mathf.Cos(angle) * 0.2f);
                var tendril = CreatePrimitive(parent, PrimitiveType.Capsule, tendrilPos, new Vector3(0.06f, 0.25f, 0.06f), color * 0.7f);
                tendril.transform.localRotation = Quaternion.Euler(Random.Range(-20, 20), 0, Random.Range(-20, 20));
            }
            
            // Ghostly head/upper form
            CreatePrimitive(parent, PrimitiveType.Sphere, new Vector3(0, 1.8f, 0), new Vector3(0.25f, 0.3f, 0.25f), color * 1.2f);
            
            // Bright glowing purple/blue eyes
            CreateGlowingEye(parent, new Vector3(-0.06f, 1.85f, 0.1f), 0.08f, new Color(0.6f, 0.4f, 1f));
            CreateGlowingEye(parent, new Vector3(0.06f, 1.85f, 0.1f), 0.08f, new Color(0.6f, 0.4f, 1f));
            
            // Make semi-transparent
            foreach (var rend in parent.GetComponentsInChildren<Renderer>())
            {
                var mat = rend.material;
                mat.SetFloat("_Mode", 3); // Transparent
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.renderQueue = 3000;
                var c = mat.color;
                c.a = 0.6f;
                mat.color = c;
            }
        }

        GameObject CreatePrimitive(GameObject parent, PrimitiveType type, Vector3 localPos, Vector3 scale, Color color)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.transform.SetParent(parent.transform);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = scale;
            obj.transform.localRotation = Quaternion.identity;
            
            // Disable collider for visual parts
            if (obj.TryGetComponent<Collider>(out var col)) col.enabled = false;
            
            var rend = obj.GetComponent<Renderer>();
            rend.material = new Material(Shader.Find("Standard"));
            rend.material.color = color;
            rend.material.SetFloat("_Metallic", 0f);
            rend.material.SetFloat("_Glossiness", 0.1f);
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            
            return obj;
        }

        /// <summary>Creates a glowing emissive eye sphere with point light.</summary>
        void CreateGlowingEye(GameObject parent, Vector3 localPos, float size, Color color)
        {
            var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eye.name = "Eye";
            eye.transform.SetParent(parent.transform);
            eye.transform.localPosition = localPos;
            eye.transform.localScale = Vector3.one * size;
            
            if (eye.TryGetComponent<Collider>(out var col)) col.enabled = false;
            
            var rend = eye.GetComponent<Renderer>();
            var mat = new Material(Shader.Find("Standard"));
            mat.color = color;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 3f);
            rend.material = mat;
            
            // Add small point light for visibility
            var light = eye.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = 1.5f;
            light.range = 5f;
            light.shadows = LightShadows.None;
        }


        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0, 1, 0, 0.3f);
            Gizmos.DrawWireSphere(transform.position, spawnRadius);
            
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, minSpawnDistance);
            Gizmos.DrawWireSphere(transform.position, maxSpawnDistance);
        }
    }
}
