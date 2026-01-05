using UnityEngine;

namespace Brandon.Inventory
{
    public enum ItemType { Consumable, Key, Document, Tool, Quest }
    
    /// <summary>
    /// ScriptableObject defining an inventory item.
    /// </summary>
    [CreateAssetMenu(fileName = "New Item", menuName = "Brandon/Inventory Item")]
    public class InventoryItem : ScriptableObject
    {
        [Header("Basic Info")]
        public string itemName;
        [TextArea(2, 4)] public string description;
        public Sprite icon;
        public ItemType itemType;
        
        [Header("Stacking")]
        public bool isStackable = true;
        public int maxStack = 99;
        
        [Header("Usage")]
        public bool isUsable = true;
        public float useValue; // Health restored, battery %, etc.
        public AudioClip useSound;
        
        [Header("Visual")]
        public GameObject worldPrefab;
        public Color itemTint = Color.white;
    }
}
