using System;
using System.Collections.Generic;

/// <summary>
/// Authoritative, ordered item storage with a capacity (player carry stack,
/// shelf stock, later customer baskets). Plain C#: no GameObjects.
///
/// Contents change only through <see cref="ItemTransfer"/>, which keeps every
/// move atomic and guarantees items are never duplicated or lost. Views
/// subscribe to <see cref="Changed"/> and rebuild from the contents.
/// </summary>
public class ItemContainer
{
    private readonly List<ItemDefinition> items = new List<ItemDefinition>();
    private int capacity;

    /// <summary>Optional filter; null accepts any item.</summary>
    public ItemDefinition AcceptedItem { get; set; }

    /// <summary>
    /// When true only one kind of item may be held at a time (the player's
    /// carry stack, expansion spec §3.3): a different item is refused, never
    /// merged or dropped.
    /// </summary>
    public bool SingleItemType { get; set; }

    /// <summary>Human-readable name for logs and assertions.</summary>
    public string Label { get; }

    /// <summary>Raised after every content or capacity change.</summary>
    public event Action<ItemContainer> Changed;

    public ItemContainer(string label, int capacity, ItemDefinition acceptedItem = null)
    {
        Label = label;
        this.capacity = Math.Max(0, capacity);
        AcceptedItem = acceptedItem;
    }

    public int Count => items.Count;
    public int Capacity => capacity;
    public int FreeSpace => Math.Max(0, capacity - items.Count);
    public bool IsFull => items.Count >= capacity;
    public bool IsEmpty => items.Count == 0;

    /// <summary>Items in order; index 0 is the bottom / first slot.</summary>
    public IReadOnlyList<ItemDefinition> Items => items;

    /// <summary>The last item added (top of a stack), or null.</summary>
    public ItemDefinition Top => items.Count > 0 ? items[items.Count - 1] : null;

    public int CountOf(ItemDefinition item)
    {
        int n = 0;
        for (int i = 0; i < items.Count; i++)
            if (items[i] == item) n++;
        return n;
    }

    public bool CanAccept(ItemDefinition item)
    {
        return item != null && !IsFull && (AcceptedItem == null || AcceptedItem == item) &&
               (!SingleItemType || items.Count == 0 || items[0] == item);
    }

    /// <summary>Raising capacity never removes items; lowering it below Count is refused.</summary>
    public bool SetCapacity(int newCapacity)
    {
        if (newCapacity < items.Count || newCapacity < 0)
            return false;

        capacity = newCapacity;
        Changed?.Invoke(this);
        return true;
    }

    // --- Mutation: only ItemTransfer calls these. ---------------------------

    internal void AddInternal(ItemDefinition item)
    {
        items.Add(item);
        Changed?.Invoke(this);
    }

    /// <summary>Removes the most recently added instance of item (LIFO).</summary>
    internal bool RemoveLastInternal(ItemDefinition item)
    {
        int index = items.LastIndexOf(item);

        if (index < 0)
            return false;

        items.RemoveAt(index);
        Changed?.Invoke(this);
        return true;
    }
}
