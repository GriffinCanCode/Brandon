using UnityEngine;
using UnityEngine.AI;

namespace Brandon.Environment
{
    /// <summary>
    /// Procedural dark forest generator for varied gameplay.
    /// Places trees, rocks, fog effects in a creepy pattern.
    /// </summary>
    public class ForestGenerator : MonoBehaviour
    {
        [Header("Generation Settings")]
        [SerializeField] private int seed;
        [SerializeField] private bool randomizeSeed = true;
        [SerializeField] private Vector2 forestSize = new(100f, 100f);
        
        [Header("Trees")]
        [SerializeField] private GameObject[] treePrefabs;
        [SerializeField] private int treeCount = 200;
        [SerializeField] private float minTreeDistance = 3f;
        [SerializeField] private Vector2 treeScaleRange = new(0.8f, 1.2f);
        
        [Header("Rocks")]
        [SerializeField] private GameObject[] rockPrefabs;
        [SerializeField] private int rockCount = 50;
        [SerializeField] private Vector2 rockScaleRange = new(0.5f, 2f);
        
        [Header("Fog")]
        [SerializeField] private bool enableFog = true;
        [SerializeField] private Color fogColor = new(0.05f, 0.05f, 0.08f);
        [SerializeField] private float fogDensity = 0.03f;
        
        [Header("Clearing")]
        [SerializeField] private Vector2 clearingCenter = Vector2.zero;
        [SerializeField] private float clearingRadius = 10f;

        private Transform treeParent;
        private Transform rockParent;

        void Start()
        {
            if (randomizeSeed) seed = Random.Range(0, int.MaxValue);
            Random.InitState(seed);
            
            SetupFog();
            CreateParents();
            GenerateTrees();
            GenerateRocks();
        }

        void SetupFog()
        {
            if (!enableFog) return;
            
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.ambientLight = fogColor * 0.5f;
        }

        void CreateParents()
        {
            treeParent = new GameObject("Trees").transform;
            treeParent.SetParent(transform);
            
            rockParent = new GameObject("Rocks").transform;
            rockParent.SetParent(transform);
        }

        void GenerateTrees()
        {
            if (treePrefabs == null || treePrefabs.Length == 0)
            {
                Debug.LogWarning("ForestGenerator: No tree prefabs assigned!");
                return;
            }

            int placed = 0;
            for (int i = 0; i < treeCount; i++)
            {
                Vector3 position = GetRandomPosition();
                
                Vector2 pos2D = new(position.x, position.z);
                if (Vector2.Distance(pos2D, clearingCenter) < clearingRadius)
                    continue;

                PlaceObject(treePrefabs[Random.Range(0, treePrefabs.Length)], 
                    position, treeScaleRange, treeParent);
                placed++;
            }
            Debug.Log($"ForestGenerator: Placed {placed} trees");
        }

        void GenerateRocks()
        {
            if (rockPrefabs == null || rockPrefabs.Length == 0)
            {
                Debug.LogWarning("ForestGenerator: No rock prefabs assigned!");
                return;
            }

            for (int i = 0; i < rockCount; i++)
            {
                Vector3 position = GetRandomPosition();
                PlaceObject(rockPrefabs[Random.Range(0, rockPrefabs.Length)], 
                    position, rockScaleRange, rockParent);
            }
            Debug.Log($"ForestGenerator: Placed {rockCount} rocks");
        }

        Vector3 GetRandomPosition()
        {
            float x = Random.Range(-forestSize.x * 0.5f, forestSize.x * 0.5f);
            float z = Random.Range(-forestSize.y * 0.5f, forestSize.y * 0.5f);
            
            if (Physics.Raycast(new Vector3(x, 100f, z), Vector3.down, out RaycastHit hit, 200f))
                return hit.point;
            
            return new Vector3(x, 0f, z);
        }

        bool IsPositionValid(Vector3 position, float minDistance)
        {
            // Check above ground to avoid conflicts with ground collider
            Collider[] colliders = Physics.OverlapSphere(position + Vector3.up * 2f, minDistance);
            return colliders.Length == 0;
        }

        void PlaceObject(GameObject prefab, Vector3 position, Vector2 scaleRange, Transform parent)
        {
            if (!prefab) return;
            
            var obj = Instantiate(prefab, position, 
                Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), parent);
            
            float scale = Random.Range(scaleRange.x, scaleRange.y);
            obj.transform.localScale = Vector3.one * scale;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(transform.position, new Vector3(forestSize.x, 10f, forestSize.y));
            
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(new Vector3(clearingCenter.x, 0f, clearingCenter.y), clearingRadius);
        }
    }
}
