using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Customer-facing product display (expansion spec §7): the tomato tray,
/// corn bin, flour shelving, bread case, egg rack, milk cooler, butter and
/// cheese cases all use this one class with different art and settings.
///
/// Authoritative stock lives in <see cref="Stock"/>; the item views under
/// <c>displayPoint</c> are rebuilt from it, so the displayed count always
/// equals the stock count.
///
/// Timing comes from the <see cref="ProximityZone"/> on the same GameObject
/// (Continuous; e.g. delay 0.15 s, interval 0.15 s): each tick moves one
/// accepted item from the player to the shelf via <see cref="ItemTransfer"/>.
///
/// Layout: index → (column, row); columns spread along X, each row moves
/// back by depthSpacing and up by rowHeight. With depthSpacing 0 the rows
/// stack straight up (sacks, boxes); with both set they form slanted tiers
/// (the original tomato tray, unchanged).
///
/// Customers: they stand at <c>customerSpot</c> (facing its forward),
/// reaching it through <c>approachPath</c> and leaving through
/// <c>leavePath</c> before joining the checkout line. Both paths are
/// optional (the starter tomato shelf needs none).
/// </summary>
[RequireComponent(typeof(ProximityZone))]
public class DisplayShelf : MonoBehaviour
{
    [Tooltip("Stable ID for saves. Never change after release.")]
    [SerializeField] private string shelfId = "";

    [Tooltip("Shown in tips and the side panel, e.g. \"Corn bin\".")]
    [SerializeField] private string displayName = "";

    [Header("Stock Settings")]
    [SerializeField] private int shelfCapacity = 20;

    [Tooltip("The only item this shelf accepts and displays.")]
    [SerializeField] private ItemDefinition acceptedItem;

    [Header("Display Settings")]
    [SerializeField] private Transform displayPoint;

    [FormerlySerializedAs("tomatoesPerRow")]
    [SerializeField] private int itemsPerRow = 5;

    [Header("Arrangement")]
    [SerializeField] private float horizontalSpacing = 0.25f;
    [SerializeField] private float depthSpacing = 0.18f;
    [SerializeField] private float rowHeight = 0.22f;

    [Tooltip("Local rotation of every displayed item (e.g. corn cobs lying sideways).")]
    [SerializeField] private Vector3 itemEuler = Vector3.zero;

    [Header("Customers")]
    [Tooltip("Where a shopper stands to take stock; they face its forward (+Z) direction.")]
    [SerializeField] private Transform customerSpot;
    [Tooltip("Waypoints walked (in order) from the entrance to the spot.")]
    [SerializeField] private Transform[] approachPath = new Transform[0];
    [Tooltip("Waypoints walked (in order) from the spot towards the checkout line.")]
    [SerializeField] private Transform[] leavePath = new Transform[0];
    [Tooltip("Relative chance a new customer picks this shelf (when it has stock).")]
    [Min(0f)] [SerializeField] private float demandWeight = 1f;
    [Tooltip("Most units one customer buys here.")]
    [Min(1)] [SerializeField] private int maxPerCustomer = 2;

    private ItemContainer stock;
    private readonly ItemViewList views = new ItemViewList();
    private ProximityZone zone;

    /// <summary>Authoritative shelf stock (customers take from here).</summary>
    public ItemContainer Stock
    {
        get
        {
            if (stock == null)
            {
                stock = new ItemContainer(name + " stock", shelfCapacity, acceptedItem);
                stock.Changed += OnStockChanged;
            }

            return stock;
        }
    }

    public int StoredCount => Stock.Count;
    /// <summary>Kept for older tests and tools; same as <see cref="StoredCount"/>.</summary>
    public int StoredTomatoes => Stock.Count;
    public string ShelfId => shelfId;
    public string DisplayName => string.IsNullOrEmpty(displayName)
        ? (acceptedItem != null ? acceptedItem.DisplayName + " shelf" : name)
        : displayName;

    /// <summary>The item this shelf holds and sells.</summary>
    public ItemDefinition AcceptedItem => acceptedItem;

    public Transform CustomerSpot => customerSpot;
    public Transform[] ApproachPath => approachPath;
    public Transform[] LeavePath => leavePath;
    public float DemandWeight => demandWeight;
    public int MaxPerCustomer => maxPerCustomer;

    /// <summary>True when the shelf exists in the world (built and active).</summary>
    public bool IsOpen => isActiveAndEnabled;

    private void Awake()
    {
        zone = GetComponent<ProximityZone>();

        _ = Stock;

        if (acceptedItem == null)
            Debug.LogWarning("DisplayShelf has no acceptedItem assigned; it will not stock.", this);

        if (displayPoint == null)
            Debug.LogWarning("DisplayShelf has no displayPoint; stock will be invisible.", this);
    }

    private void OnEnable()
    {
        if (zone == null)
            zone = GetComponent<ProximityZone>();

        zone.Ticked += Deposit;
        zone.TickCondition = CanDeposit;
    }

    private void OnDisable()
    {
        zone.Ticked -= Deposit;

        if (zone.TickCondition == (System.Func<PlayerCarryStack, bool>)CanDeposit)
            zone.TickCondition = null;
    }

    private void OnDestroy()
    {
        if (stock != null)
            stock.Changed -= OnStockChanged;

        views.Clear();
    }

    // Stop stocking when the player has nothing this shelf accepts
    // or when the shelf is full.
    private bool CanDeposit(PlayerCarryStack player)
    {
        return acceptedItem != null &&
               player.Carried.CountOf(acceptedItem) > 0 &&
               !Stock.IsFull;
    }

    private void Deposit(PlayerCarryStack player)
    {
        TryStockFrom(player.Carried);
    }

    /// <summary>
    /// Moves one accepted item from <paramref name="source"/> onto the shelf
    /// (players through the zone; helpers call it directly). Atomic.
    /// </summary>
    public bool TryStockFrom(ItemContainer source)
    {
        return acceptedItem != null && ItemTransfer.TryMove(source, Stock, acceptedItem);
    }

    private void OnStockChanged(ItemContainer container)
    {
        views.Sync(container.Items, displayPoint, DisplayPosition, Quaternion.Euler(itemEuler));
    }

    // Unchanged layout formula from the original tomato shelf.
    private Vector3 DisplayPosition(int index)
    {
        int columns = Mathf.Max(1, itemsPerRow);

        int column = index % columns;
        int row = index / columns;

        float x = (column - (columns - 1) / 2f) * horizontalSpacing;
        float z = row * depthSpacing;
        float y = row * rowHeight;

        return new Vector3(x, y, z);
    }
}
