using System;
using System.Collections.Generic;
using UnityEngine;
using PilotCat.Core;

[Serializable]
public class InventoryEntry
{
    public ItemType itemType;
    public int count;
    public int maxCapacity = 99;
}

public class PilotInventory : MonoBehaviour
{
    [SerializeField] private List<InventoryEntry> entries = new List<InventoryEntry>();

    public event Action<ItemType, int> OnItemChanged;

    public int GetCount(ItemType type)
    {
        var entry = FindOrCreate(type, createIfMissing: false);
        return entry != null ? entry.count : 0;
    }

    public void SetCount(ItemType type, int newCount)
    {
        var entry = FindOrCreate(type, createIfMissing: true);
        int clamped = Mathf.Clamp(newCount, 0, entry.maxCapacity > 0 ? entry.maxCapacity : 99);
        if (entry.count == clamped) return;

        entry.count = clamped;
        OnItemChanged?.Invoke(type, entry.count);
    }

    public int AddItem(ItemType type, int amount)
    {
        if (amount <= 0) return 0;

        var entry = FindOrCreate(type, createIfMissing: true);
        int spaceLeft = Mathf.Max(0, entry.maxCapacity - entry.count);
        int added = Mathf.Min(amount, spaceLeft);

        if (added > 0)
        {
            entry.count += added;
            OnItemChanged?.Invoke(type, entry.count);
        }

        return added;
    }

    public bool TrySpendItem(ItemType type, int amount)
    {
        if (amount <= 0) return true;

        var entry = FindOrCreate(type, createIfMissing: false);
        if (entry == null || entry.count < amount) return false;

        entry.count -= amount;
        OnItemChanged?.Invoke(type, entry.count);
        return true;
    }

    public void SetEntries(IEnumerable<InventoryEntry> loadedEntries)
    {
        entries.Clear();
        if (loadedEntries != null)
        {
            foreach (var item in loadedEntries)
            {
                entries.Add(new InventoryEntry
                {
                    itemType = item.itemType,
                    count = item.count,
                    maxCapacity = item.maxCapacity > 0 ? item.maxCapacity : 99
                });
            }
        }

        foreach (var item in entries)
        {
            OnItemChanged?.Invoke(item.itemType, item.count);
        }
    }

    public List<InventoryEntry> GetSnapshot()
    {
        var copy = new List<InventoryEntry>(entries.Count);
        foreach (var item in entries)
        {
            copy.Add(new InventoryEntry
            {
                itemType = item.itemType,
                count = item.count,
                maxCapacity = item.maxCapacity
            });
        }
        return copy;
    }

    private InventoryEntry FindOrCreate(ItemType type, bool createIfMissing)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].itemType == type)
                return entries[i];
        }

        if (!createIfMissing) return null;

        var created = new InventoryEntry { itemType = type, count = 0, maxCapacity = 99 };
        entries.Add(created);
        return created;
    }
}