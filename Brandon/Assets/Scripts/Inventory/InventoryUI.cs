using UnityEngine;
using UnityEngine.UI;
using Brandon.Core;

namespace Brandon.Inventory
{
    /// <summary>
    /// Dark horror-themed inventory UI with hotbar and full inventory panel.
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        [Header("Hotbar")]
        [SerializeField] private RectTransform hotbarContainer;
        [SerializeField] private GameObject slotPrefab;
        [SerializeField] private int hotbarSlots = 6;
        
        [Header("Full Inventory Panel")]
        [SerializeField] private CanvasGroup inventoryPanel;
        [SerializeField] private RectTransform inventoryGrid;
        [SerializeField] private Text itemNameText;
        [SerializeField] private Text itemDescText;
        
        [Header("Styling")]
        [SerializeField] private Color normalSlotColor = new(0.1f, 0.1f, 0.12f, 0.85f);
        [SerializeField] private Color selectedSlotColor = new(0.8f, 0.15f, 0.15f, 0.9f);
        [SerializeField] private Color emptyIconColor = new(0.2f, 0.2f, 0.22f, 0.5f);
        
        private InventorySlotUI[] hotbarSlotUIs;
        private InventorySlotUI[] gridSlotUIs;
        private bool isOpen;
        
        void Start()
        {
            CreateHotbar();
            CreateInventoryGrid();
            
            if (InventoryManager.Instance)
            {
                InventoryManager.Instance.OnInventoryChanged += RefreshUI;
                InventoryManager.Instance.OnSlotSelected += OnSlotSelected;
            }
            
            if (inventoryPanel) inventoryPanel.alpha = 0f;
            SetPanelInteractable(false);
            RefreshUI();
        }
        
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I))
                ToggleInventory();
        }
        
        void CreateHotbar()
        {
            if (!hotbarContainer || !slotPrefab) return;
            
            hotbarSlotUIs = new InventorySlotUI[hotbarSlots];
            for (int i = 0; i < hotbarSlots; i++)
            {
                var slotObj = Instantiate(slotPrefab, hotbarContainer);
                hotbarSlotUIs[i] = slotObj.GetComponent<InventorySlotUI>() 
                    ?? slotObj.AddComponent<InventorySlotUI>();
                hotbarSlotUIs[i].Initialize(i, normalSlotColor, emptyIconColor);
            }
        }
        
        void CreateInventoryGrid()
        {
            if (!inventoryGrid || !slotPrefab || InventoryManager.Instance == null) return;
            
            int totalSlots = InventoryManager.Instance.MaxSlots;
            gridSlotUIs = new InventorySlotUI[totalSlots];
            
            for (int i = 0; i < totalSlots; i++)
            {
                var slotObj = Instantiate(slotPrefab, inventoryGrid);
                gridSlotUIs[i] = slotObj.GetComponent<InventorySlotUI>() 
                    ?? slotObj.AddComponent<InventorySlotUI>();
                gridSlotUIs[i].Initialize(i, normalSlotColor, emptyIconColor);
                
                int idx = i;
                gridSlotUIs[i].OnClicked += () => InventoryManager.Instance.SelectSlot(idx);
            }
        }
        
        void RefreshUI()
        {
            if (InventoryManager.Instance == null) return;
            
            var slots = InventoryManager.Instance.Slots;
            
            // Update hotbar
            if (hotbarSlotUIs != null)
            {
                for (int i = 0; i < hotbarSlotUIs.Length && i < slots.Count; i++)
                    hotbarSlotUIs[i].SetSlot(slots[i]);
            }
            
            // Update grid
            if (gridSlotUIs != null)
            {
                for (int i = 0; i < gridSlotUIs.Length && i < slots.Count; i++)
                    gridSlotUIs[i].SetSlot(slots[i]);
            }
            
            UpdateSelection(InventoryManager.Instance.SelectedIndex);
            UpdateItemInfo();
        }
        
        void OnSlotSelected(int index) => UpdateSelection(index);
        
        void UpdateSelection(int index)
        {
            // Hotbar selection
            if (hotbarSlotUIs != null)
            {
                for (int i = 0; i < hotbarSlotUIs.Length; i++)
                    hotbarSlotUIs[i].SetSelected(i == index, selectedSlotColor, normalSlotColor);
            }
            
            // Grid selection
            if (gridSlotUIs != null)
            {
                for (int i = 0; i < gridSlotUIs.Length; i++)
                    gridSlotUIs[i].SetSelected(i == index, selectedSlotColor, normalSlotColor);
            }
            
            UpdateItemInfo();
        }
        
        void UpdateItemInfo()
        {
            if (InventoryManager.Instance == null) return;
            
            var slot = InventoryManager.Instance.Slots[InventoryManager.Instance.SelectedIndex];
            
            if (itemNameText)
                itemNameText.text = slot.IsEmpty ? "" : slot.item.itemName;
            if (itemDescText)
                itemDescText.text = slot.IsEmpty ? "" : slot.item.description;
        }
        
        public void ToggleInventory()
        {
            isOpen = !isOpen;
            
            if (inventoryPanel)
            {
                inventoryPanel.alpha = isOpen ? 1f : 0f;
                SetPanelInteractable(isOpen);
            }
            
            // Pause game when inventory open
            if (isOpen && GameManager.Instance?.CurrentState == GameState.Playing)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (!isOpen && GameManager.Instance?.CurrentState == GameState.Playing)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
        
        void SetPanelInteractable(bool interactable)
        {
            if (!inventoryPanel) return;
            inventoryPanel.interactable = interactable;
            inventoryPanel.blocksRaycasts = interactable;
        }
        
        void OnDestroy()
        {
            if (InventoryManager.Instance)
            {
                InventoryManager.Instance.OnInventoryChanged -= RefreshUI;
                InventoryManager.Instance.OnSlotSelected -= OnSlotSelected;
            }
        }
    }
}
