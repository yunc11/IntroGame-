using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class InventorySlot
{
    [SerializeField] private ItemDefinition item;
    [SerializeField] private int quantity;

    public ItemDefinition Item => item;
    public int Quantity => quantity;
    public bool IsEmpty => item == null || quantity <= 0;

    public void Set(ItemDefinition newItem, int newQuantity)
    {
        item = newItem;
        quantity = newQuantity;
    }

    public void Clear()
    {
        item = null;
        quantity = 0;
    }
}

/// <summary>
/// General-purpose item inventory. Energy Cores remain in PlayerInventory.
/// </summary>
public class ItemInventory : MonoBehaviour
{
    [SerializeField, Min(1)] private int capacity = 24;
    [SerializeField] private List<InventorySlot> slots = new List<InventorySlot>();

    public event Action OnInventoryChanged;

    public IReadOnlyList<InventorySlot> Slots => slots;
    public int Capacity => slots.Count;

    private void Awake()
    {
        // Set up fixed slots without replacing items already assigned in the Inspector.
        capacity = Mathf.Max(1, capacity);
        while (slots.Count < capacity)
            slots.Add(new InventorySlot());

        if (slots.Count > capacity)
            Debug.LogWarning("ItemInventory: Extra slots exist beyond the configured capacity.", this);
    }

    public int Count(ItemDefinition item)
    {
        if (item == null) return 0;

        int total = 0;
        foreach (InventorySlot slot in slots)
        {
            if (!slot.IsEmpty && slot.Item == item)
                total += slot.Quantity;
        }

        return total;
    }

    /// <summary>
    /// Adds the full amount, or makes no changes if there is insufficient room.
    /// </summary>
    public bool TryAdd(ItemDefinition item, int amount)
    {
        if (item == null || amount <= 0) return false;

        long available = 0;
        foreach (InventorySlot slot in slots)
        {
            if (slot.IsEmpty)
                available += item.MaxStackSize;
            else if (slot.Item == item)
                available += Mathf.Max(0, item.MaxStackSize - slot.Quantity);
        }

        if (available < amount) return false;

        int remaining = amount;

        // Fill existing stacks before using empty slots.
        foreach (InventorySlot slot in slots)
        {
            if (remaining == 0) break;
            if (slot.IsEmpty || slot.Item != item) continue;

            int added = Mathf.Min(remaining, item.MaxStackSize - slot.Quantity);
            if (added <= 0) continue;

            slot.Set(item, slot.Quantity + added);
            remaining -= added;
        }

        foreach (InventorySlot slot in slots)
        {
            if (remaining == 0) break;
            if (!slot.IsEmpty) continue;

            int added = Mathf.Min(remaining, item.MaxStackSize);
            slot.Set(item, added);
            remaining -= added;
        }

        OnInventoryChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Removes the full amount, or makes no changes if there aren't enough items.
    /// </summary>
    public bool TryRemove(ItemDefinition item, int amount)
    {
        if (item == null || amount <= 0 || Count(item) < amount)
            return false;

        int remaining = amount;
        for (int i = slots.Count - 1; i >= 0 && remaining > 0; i--)
        {
            InventorySlot slot = slots[i];
            if (slot.IsEmpty || slot.Item != item) continue;

            int removed = Mathf.Min(slot.Quantity, remaining);
            int newQuantity = slot.Quantity - removed;

            if (newQuantity == 0) slot.Clear();
            else slot.Set(item, newQuantity);

            remaining -= removed;
        }

        OnInventoryChanged?.Invoke();
        return true;
    }
}
