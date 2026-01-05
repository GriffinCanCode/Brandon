using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

namespace Brandon.Environment
{
    /// <summary>
    /// Simple runtime NavMesh baking for procedural forest.
    /// Bakes NavMesh after forest generation completes.
    /// </summary>
    [RequireComponent(typeof(NavMeshSurface))]
    public class NavMeshBuilder : MonoBehaviour
    {
        [SerializeField] private float buildDelay = 1.5f;
        [SerializeField] private bool rebuildOnStart = true;
        
        private NavMeshSurface surface;
        
        public static NavMeshBuilder Instance { get; private set; }
        public static bool IsNavMeshReady { get; private set; }
        
        public static event System.Action OnNavMeshBuilt;

        void Awake()
        {
            Instance = this;
            surface = GetComponent<NavMeshSurface>();
            IsNavMeshReady = false;
        }

        void Start()
        {
            if (rebuildOnStart) Invoke(nameof(BuildNavMesh), buildDelay);
        }

        public void BuildNavMesh()
        {
            if (!surface)
            {
                Debug.LogError("[NavMeshBuilder] No NavMeshSurface component found!");
                return;
            }
            
            Debug.Log("[NavMeshBuilder] Building NavMesh...");
            surface.BuildNavMesh();
            IsNavMeshReady = true;
            Debug.Log("[NavMeshBuilder] NavMesh built successfully!");
            OnNavMeshBuilt?.Invoke();
        }
    }
}
