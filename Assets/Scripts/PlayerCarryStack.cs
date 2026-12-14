using UnityEngine;

/// <summary>
/// The player's physical carried stack. The authoritative contents live in
/// <see cref="Carried"/> (an <see cref="ItemContainer"/>); the GameObjects
/// stacked on <c>carryPoint</c> are only views rebuilt from that data.
/// Items move in and out exclusively through <see cref="ItemTransfer"/>.
/// </summary>
public class PlayerCarryStack : MonoBehaviour
{
    [Header("Carry Settings")]
    [SerializeField] private int carryCapacity = 3;

    [Header("Visual Settings")]
    [Tooltip("Anchor the stack is built upward from. Item spacing comes from each ItemDefinition's stackHeight.")]
    [SerializeField] private Transform carryPoint;

    private ItemContainer carried;
    private readonly ItemViewList views = new ItemViewList();

    /// <summary>Authoritative carried items (bottom first).</summary>
    public ItemContainer Carried
    {
        get
        {
            if (carried == null)
            {
                carried = new ItemContainer("Player carry", carryCapacity);
                carried.SingleItemType = true; // one product type per stack (expansion §3.3)
                carried.Changed += OnCarriedChanged;
            }

            return carried;
        }
    }

    public int CurrentAmount => Carried.Count;

    public int CarryCapacity => Carried.Capacity;

    public bool IsFull => Carried.IsFull;

    public bool IsEmpty => Carried.IsEmpty;

    private void Awake()
    {
        _ = Carried;

        if (carryPoint == null)
            Debug.LogWarning("PlayerCarryStack has no carryPoint; carried items will be invisible.", this);
    }

    private void OnDestroy()
    {
        if (carried != null)
            carried.Changed -= OnCarriedChanged;

        views.Clear();
    }

    public void UpgradeCapacity(int increase)
    {
        if (increase <= 0)
            return;

        if (Carried.SetCapacity(Carried.Capacity + increase))
        {
            carryCapacity = Carried.Capacity;
            Debug.Log("New carrying capacity: " + carryCapacity);
        }
    }

    private void OnCarriedChanged(ItemContainer container)
    {
        views.Sync(container.Items, carryPoint, StackPosition);
    }

    // Items stack straight up from carryPoint; each item's height comes from
    // its definition (tomato 0.35 = previous fixed stackSpacing).
    private Vector3 StackPosition(int index)
    {
        float y = 0f;

        for (int i = 0; i < index; i++)
            y += Carried.Items[i].StackHeight;

        return new Vector3(0f, y, 0f);
    }
}
