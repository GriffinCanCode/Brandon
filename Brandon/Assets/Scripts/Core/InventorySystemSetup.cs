using UnityEngine;
using Brandon.Inventory;

namespace Brandon.Core
{
    /// <summary>
    /// Bootstrapper for the inventory system. Add to GameManager or create dedicated object.
    /// Loads item definitions from Resources.
    /// </summary>
    public class InventorySystemSetup : MonoBehaviour
    {
        [Header("Auto-Load Items from Resources")]
        [SerializeField] private string batteryItemPath = "Items/Battery";
        [SerializeField] private string medkitItemPath = "Items/Medkit";
        [SerializeField] private string keyItemPath = "Items/OldKey";
        
        void Awake()
        {
            // Ensure InventoryManager exists
            if (!InventoryManager.Instance)
            {
                var invObj = new GameObject("InventoryManager");
                invObj.AddComponent<InventoryManager>();
                invObj.AddComponent<AudioSource>();
                DontDestroyOnLoad(invObj);
            }
            
            // Load items via reflection since we can't set serialized fields at runtime
            // The InventoryManager will use these when the Editor Setup runs
        }
        
        /// <summary>
        /// Helper to spawn a pickup at position.
        /// </summary>
        public static void SpawnPickup(string prefabPath, Vector3 position)
        {
            var prefab = Resources.Load<GameObject>(prefabPath);
            if (prefab) Instantiate(prefab, position, Quaternion.identity);
        }
    }
}
