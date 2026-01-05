using System;

namespace Brandon.Inventory
{
    /// <summary>
    /// Data container for a single inventory slot.
    /// </summary>
    [Serializable]
    public class InventorySlot
    {
        public InventoryItem item;
        public int quantity;
        
        public bool IsEmpty => item == null || quantity <= 0;
        
        public InventorySlot() { }
        
        public InventorySlot(InventoryItem item, int quantity = 1)
        {
            this.item = item;
            this.quantity = quantity;
        }
        
        public void Clear()
        {
            item = null;
            quantity = 0;
        }
        
        public int AddToStack(int amount)
        {
            if (item == null || !item.isStackable) return amount;
            
            int canAdd = item.maxStack - quantity;
            int toAdd = Math.Min(canAdd, amount);
            quantity += toAdd;
            return amount - toAdd; // Return overflow
        }
        
        public int RemoveFromStack(int amount)
        {
            int toRemove = Math.Min(quantity, amount);
            quantity -= toRemove;
            if (quantity <= 0) Clear();
            return toRemove;
        }
    }
}
