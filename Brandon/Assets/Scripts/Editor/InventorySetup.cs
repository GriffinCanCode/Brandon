#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using Brandon.Inventory;

namespace Brandon.Editor
{
    /// <summary>
    /// Editor utility to create inventory items and prefabs for the horror game.
    /// </summary>
    public static class InventorySetup
    {
        private const string ITEMS_PATH = "Assets/Resources/Items/";
        private const string PREFABS_PATH = "Assets/Prefabs/Items/";
        private const string MATERIALS_PATH = "Assets/Materials/Items/";
        
        [MenuItem("Brandon/Setup Inventory System")]
        public static void SetupInventory()
        {
            EnsureDirectories();
            CreateMaterials();
            CreateItems();
            CreatePickupPrefabs();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Brandon] Inventory system setup complete!");
        }
        
        static void EnsureDirectories()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) 
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Items")) 
                AssetDatabase.CreateFolder("Assets/Resources", "Items");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Items")) 
                AssetDatabase.CreateFolder("Assets/Prefabs", "Items");
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Items")) 
                AssetDatabase.CreateFolder("Assets/Materials", "Items");
        }
        
        static void CreateMaterials()
        {
            // Dark metallic for battery
            CreateMaterial("BatteryMat", new Color(0.2f, 0.2f, 0.25f), 0.7f, 0.4f);
            // Rust red for medkit
            CreateMaterial("MedkitMat", new Color(0.6f, 0.15f, 0.1f), 0.3f, 0.6f);
            // Aged brass for key
            CreateMaterial("KeyMat", new Color(0.6f, 0.45f, 0.15f), 0.8f, 0.3f);
            // Yellowed paper for note
            CreateMaterial("NoteMat", new Color(0.85f, 0.8f, 0.6f), 0f, 0.9f);
        }
        
        static void CreateMaterial(string name, Color color, float metallic, float smoothness)
        {
            string path = $"{MATERIALS_PATH}{name}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path)) return;
            
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = color
            };
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            
            AssetDatabase.CreateAsset(mat, path);
        }
        
        static void CreateItems()
        {
            // Battery Item
            CreateItem("Battery", ItemType.Consumable, 
                "A worn battery pack. Use to recharge your flashlight.",
                50f, true, 5, new Color(1f, 0.9f, 0.3f));
            
            // Medkit Item  
            CreateItem("Medkit", ItemType.Consumable,
                "A dusty first aid kit. Restores health when used.",
                30f, true, 3, new Color(0.8f, 0.2f, 0.2f));
            
            // Key Item
            CreateItem("OldKey", ItemType.Key,
                "A tarnished brass key. Opens... something.",
                0f, false, 1, new Color(0.7f, 0.5f, 0.2f));
            
            // Note Item
            CreateItem("Note", ItemType.Document,
                "A crumpled note. Someone was here before you...",
                0f, true, 10, new Color(0.9f, 0.85f, 0.7f));
        }
        
        static void CreateItem(string name, ItemType type, string desc, float useValue, bool stackable, int maxStack, Color tint)
        {
            string path = $"{ITEMS_PATH}{name}.asset";
            if (AssetDatabase.LoadAssetAtPath<InventoryItem>(path)) return;
            
            var item = ScriptableObject.CreateInstance<InventoryItem>();
            item.itemName = name;
            item.description = desc;
            item.itemType = type;
            item.useValue = useValue;
            item.isUsable = type == ItemType.Consumable;
            item.isStackable = stackable;
            item.maxStack = maxStack;
            item.itemTint = tint;
            
            AssetDatabase.CreateAsset(item, path);
        }
        
        static void CreatePickupPrefabs()
        {
            CreateBatteryPrefab();
            CreateMedkitPrefab();
            CreateKeyPrefab();
            CreateNotePrefab();
        }
        
        static void CreateBatteryPrefab()
        {
            string path = $"{PREFABS_PATH}BatteryPickup.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) return;
            
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            obj.name = "BatteryPickup";
            obj.transform.localScale = new Vector3(0.15f, 0.3f, 0.15f);
            
            ApplyMaterial(obj, "BatteryMat");
            SetupPickupComponent(obj, "Battery");
            
            PrefabUtility.SaveAsPrefabAsset(obj, path);
            Object.DestroyImmediate(obj);
        }
        
        static void CreateMedkitPrefab()
        {
            string path = $"{PREFABS_PATH}MedkitPickup.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) return;
            
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = "MedkitPickup";
            obj.transform.localScale = new Vector3(0.4f, 0.15f, 0.3f);
            
            // Add cross detail
            var cross1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cross1.name = "Cross1";
            cross1.transform.SetParent(obj.transform);
            cross1.transform.localPosition = new Vector3(0, 0.08f, 0);
            cross1.transform.localScale = new Vector3(0.5f, 0.02f, 0.15f);
            
            var cross2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cross2.name = "Cross2";
            cross2.transform.SetParent(obj.transform);
            cross2.transform.localPosition = new Vector3(0, 0.08f, 0);
            cross2.transform.localScale = new Vector3(0.15f, 0.02f, 0.5f);
            
            ApplyMaterial(obj, "MedkitMat");
            // White cross
            var whiteMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = Color.white };
            cross1.GetComponent<Renderer>().sharedMaterial = whiteMat;
            cross2.GetComponent<Renderer>().sharedMaterial = whiteMat;
            
            SetupPickupComponent(obj, "Medkit");
            
            PrefabUtility.SaveAsPrefabAsset(obj, path);
            Object.DestroyImmediate(obj);
        }
        
        static void CreateKeyPrefab()
        {
            string path = $"{PREFABS_PATH}KeyPickup.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) return;
            
            var obj = new GameObject("KeyPickup");
            
            // Key handle (ring)
            var handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handle.name = "Handle";
            handle.transform.SetParent(obj.transform);
            handle.transform.localPosition = new Vector3(0, 0, -0.15f);
            handle.transform.localScale = new Vector3(0.12f, 0.02f, 0.12f);
            
            // Key shaft
            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shaft.name = "Shaft";
            shaft.transform.SetParent(obj.transform);
            shaft.transform.localPosition = new Vector3(0, 0, 0.05f);
            shaft.transform.localScale = new Vector3(0.03f, 0.02f, 0.3f);
            
            // Key teeth
            var teeth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            teeth.name = "Teeth";
            teeth.transform.SetParent(obj.transform);
            teeth.transform.localPosition = new Vector3(0.03f, 0, 0.15f);
            teeth.transform.localScale = new Vector3(0.06f, 0.02f, 0.1f);
            
            var keyMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIALS_PATH}KeyMat.mat");
            foreach (var r in obj.GetComponentsInChildren<Renderer>())
                r.sharedMaterial = keyMat;
            
            // Add collider to root
            var col = obj.AddComponent<BoxCollider>();
            col.size = new Vector3(0.2f, 0.1f, 0.5f);
            col.isTrigger = true;
            
            SetupPickupComponent(obj, "OldKey");
            
            PrefabUtility.SaveAsPrefabAsset(obj, path);
            Object.DestroyImmediate(obj);
        }
        
        static void CreateNotePrefab()
        {
            string path = $"{PREFABS_PATH}NotePickup.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) return;
            
            var obj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            obj.name = "NotePickup";
            obj.transform.localScale = new Vector3(0.3f, 0.4f, 1f);
            obj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            
            // Make it a 3D plane
            Object.DestroyImmediate(obj.GetComponent<MeshCollider>());
            var col = obj.AddComponent<BoxCollider>();
            col.size = new Vector3(1f, 1f, 0.05f);
            col.isTrigger = true;
            
            ApplyMaterial(obj, "NoteMat");
            SetupPickupComponent(obj, "Note");
            
            PrefabUtility.SaveAsPrefabAsset(obj, path);
            Object.DestroyImmediate(obj);
        }
        
        static void ApplyMaterial(GameObject obj, string matName)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIALS_PATH}{matName}.mat");
            var renderer = obj.GetComponent<Renderer>();
            if (renderer && mat) renderer.sharedMaterial = mat;
        }
        
        static void SetupPickupComponent(GameObject obj, string itemName)
        {
            var pickup = obj.AddComponent<ItemPickup>();
            var item = AssetDatabase.LoadAssetAtPath<InventoryItem>($"{ITEMS_PATH}{itemName}.asset");
            
            // Use SerializedObject to set private fields
            var so = new SerializedObject(pickup);
            so.FindProperty("item").objectReferenceValue = item;
            so.FindProperty("quantity").intValue = 1;
            so.FindProperty("enableGlow").boolValue = true;
            so.FindProperty("glowColor").colorValue = item?.itemTint ?? Color.white;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
