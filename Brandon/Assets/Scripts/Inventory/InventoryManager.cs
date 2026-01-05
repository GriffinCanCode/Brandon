using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Brandon.Core;
using Brandon.Player;

namespace Brandon.Inventory
{
    /// <summary>
    /// Central inventory management with event-driven updates.
    /// </summary>
    public class InventoryManager : MonoBehaviour
    {
        public static InventoryManager Instance { get; private set; }
        
        [Header("Config")]
        [SerializeField] private int maxSlots = 12;
        [SerializeField] private AudioSource audioSource;
        
        [Header("Item Definitions (auto-loads from Resources/Items if null)")]
        [SerializeField] private InventoryItem batteryItem;
        [SerializeField] private InventoryItem medkitItem;
        [SerializeField] private InventoryItem keyItem;
        
        [Header("Resource Paths")]
        [SerializeField] private string batteryPath = "Items/Battery";
        [SerializeField] private string medkitPath = "Items/Medkit";
        [SerializeField] private string keyPath = "Items/OldKey";
        
        private List<InventorySlot> slots = new();
        private int selectedIndex;
        
        public IReadOnlyList<InventorySlot> Slots => slots;
        public int SelectedIndex => selectedIndex;
        public int MaxSlots => maxSlots;
        public InventoryItem BatteryItem => batteryItem;
        public InventoryItem MedkitItem => medkitItem;
        public InventoryItem KeyItem => keyItem;
        
        public event Action OnInventoryChanged;
        public event Action<int> OnSlotSelected;
        public event Action<InventoryItem> OnItemUsed;
        
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            
            // Auto-load items from Resources if not assigned
            batteryItem ??= Resources.Load<InventoryItem>(batteryPath);
            medkitItem ??= Resources.Load<InventoryItem>(medkitPath);
            keyItem ??= Resources.Load<InventoryItem>(keyPath);
            
            slots = new List<InventorySlot>(maxSlots);
            for (int i = 0; i < maxSlots; i++) slots.Add(new InventorySlot());
        }
        
        void Update()
        {
            if (GameManager.Instance?.IsPaused == true) return;
            HandleHotkeys();
        }
        
        void HandleHotkeys()
        {
            // Number keys 1-9 for quick select
            for (int i = 0; i < Mathf.Min(9, maxSlots); i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    SelectSlot(i);
                    break;
                }
            }
            
            // Scroll wheel selection
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll != 0)
            {
                int dir = scroll > 0 ? -1 : 1;
                SelectSlot((selectedIndex + dir + maxSlots) % maxSlots);
            }
            
            // Use selected item with Q key (E is often interact)
            if (Input.GetKeyDown(KeyCode.Q)) UseSelectedItem();
        }
        
        public void SelectSlot(int index)
        {
            if (index < 0 || index >= maxSlots) return;
            selectedIndex = index;
            OnSlotSelected?.Invoke(index);
        }
        
        public bool AddItem(InventoryItem item, int amount = 1)
        {
            if (item == null || amount <= 0) return false;
            
            int remaining = amount;
            
            // Try stacking with existing
            if (item.isStackable)
            {
                foreach (var slot in slots.Where(s => s.item == item))
                {
                    remaining = slot.AddToStack(remaining);
                    if (remaining <= 0) break;
                }
            }
            
            // Add to empty slots
            while (remaining > 0)
            {
                var emptySlot = slots.FirstOrDefault(s => s.IsEmpty);
                if (emptySlot == null) return amount != remaining; // Inventory full
                
                emptySlot.item = item;
                int toAdd = item.isStackable ? Mathf.Min(remaining, item.maxStack) : 1;
                emptySlot.quantity = toAdd;
                remaining -= toAdd;
            }
            
            OnInventoryChanged?.Invoke();
            return true;
        }
        
        public bool RemoveItem(InventoryItem item, int amount = 1)
        {
            if (item == null) return false;
            
            int remaining = amount;
            foreach (var slot in slots.Where(s => s.item == item))
            {
                remaining -= slot.RemoveFromStack(remaining);
                if (remaining <= 0) break;
            }
            
            OnInventoryChanged?.Invoke();
            return remaining <= 0;
        }
        
        public int GetItemCount(InventoryItem item) =>
            item == null ? 0 : slots.Where(s => s.item == item).Sum(s => s.quantity);
        
        public bool HasItem(InventoryItem item, int amount = 1) => GetItemCount(item) >= amount;
        
        public void UseSelectedItem()
        {
            var slot = slots[selectedIndex];
            if (slot.IsEmpty || !slot.item.isUsable) return;
            
            if (TryUseItem(slot.item))
            {
                if (slot.item.useSound && audioSource)
                    audioSource.PlayOneShot(slot.item.useSound);
                    
                slot.RemoveFromStack(1);
                OnInventoryChanged?.Invoke();
                OnItemUsed?.Invoke(slot.item);
            }
        }
        
        bool TryUseItem(InventoryItem item)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (!player) return false;
            
            switch (item.itemType)
            {
                case ItemType.Consumable when item == batteryItem:
                    var flashlight = player.GetComponentInChildren<PlayerFlashlight>();
                    if (flashlight) { flashlight.AddBattery(item.useValue); return true; }
                    break;
                    
                case ItemType.Consumable when item == medkitItem:
                    Debug.Log($"[Inventory] Used medkit, restored {item.useValue} health");
                    return true;
            }
            return false;
        }
        
        public void Clear()
        {
            foreach (var slot in slots) slot.Clear();
            OnInventoryChanged?.Invoke();
        }
        
        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
