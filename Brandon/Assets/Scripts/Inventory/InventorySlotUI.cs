using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Brandon.Inventory
{
    /// <summary>
    /// Individual slot UI component with horror styling.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class InventorySlotUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image background;
        [SerializeField] private Image icon;
        [SerializeField] private Text quantityText;
        [SerializeField] private Text hotkeyText;
        
        private int slotIndex;
        private Color normalColor;
        private Color emptyIconColor;
        private bool isHovered;
        
        public event Action OnClicked;
        
        public void Initialize(int index, Color normal, Color emptyIcon)
        {
            slotIndex = index;
            normalColor = normal;
            emptyIconColor = emptyIcon;
            
            background ??= GetComponent<Image>();
            
            // Create icon if not assigned
            if (!icon)
            {
                var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(transform, false);
                icon = iconObj.GetComponent<Image>();
                var rt = iconObj.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(48, 48);
            }
            
            // Create quantity text if not assigned
            if (!quantityText)
            {
                var textObj = new GameObject("Quantity", typeof(RectTransform), typeof(Text));
                textObj.transform.SetParent(transform, false);
                quantityText = textObj.GetComponent<Text>();
                var rt = textObj.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(1, 0);
                rt.anchorMax = new Vector2(1, 0);
                rt.pivot = new Vector2(1, 0);
                rt.anchoredPosition = new Vector2(-4, 4);
                rt.sizeDelta = new Vector2(30, 20);
                quantityText.alignment = TextAnchor.LowerRight;
                quantityText.fontSize = 14;
                quantityText.fontStyle = FontStyle.Bold;
                quantityText.color = new Color(0.9f, 0.9f, 0.9f);
            }
            
            // Create hotkey text if not assigned
            if (!hotkeyText)
            {
                var textObj = new GameObject("Hotkey", typeof(RectTransform), typeof(Text));
                textObj.transform.SetParent(transform, false);
                hotkeyText = textObj.GetComponent<Text>();
                var rt = textObj.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0, 1);
                rt.anchorMax = new Vector2(0, 1);
                rt.pivot = new Vector2(0, 1);
                rt.anchoredPosition = new Vector2(4, -4);
                rt.sizeDelta = new Vector2(20, 16);
                hotkeyText.alignment = TextAnchor.UpperLeft;
                hotkeyText.fontSize = 12;
                hotkeyText.color = new Color(0.6f, 0.6f, 0.6f);
            }
            
            // Show hotkey number (1-9)
            if (hotkeyText && index < 9)
                hotkeyText.text = (index + 1).ToString();
            
            if (background) background.color = normalColor;
        }
        
        public void SetSlot(InventorySlot slot)
        {
            bool isEmpty = slot == null || slot.IsEmpty;
            
            if (icon)
            {
                icon.enabled = !isEmpty;
                if (!isEmpty && slot.item.icon)
                {
                    icon.sprite = slot.item.icon;
                    icon.color = slot.item.itemTint;
                }
                else if (!isEmpty)
                {
                    icon.color = emptyIconColor;
                }
            }
            
            if (quantityText)
            {
                quantityText.enabled = !isEmpty && slot.quantity > 1;
                if (!isEmpty) quantityText.text = slot.quantity.ToString();
            }
        }
        
        public void SetSelected(bool selected, Color selectedColor, Color normalColor)
        {
            this.normalColor = normalColor;
            if (background)
                background.color = selected ? selectedColor : (isHovered ? LightenColor(normalColor) : normalColor);
        }
        
        public void OnPointerClick(PointerEventData eventData) => OnClicked?.Invoke();
        
        public void OnPointerEnter(PointerEventData eventData)
        {
            isHovered = true;
            if (background) background.color = LightenColor(background.color);
        }
        
        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
            if (background) background.color = normalColor;
        }
        
        static Color LightenColor(Color c) => new(
            Mathf.Min(c.r + 0.1f, 1f),
            Mathf.Min(c.g + 0.1f, 1f),
            Mathf.Min(c.b + 0.1f, 1f),
            c.a
        );
    }
}
