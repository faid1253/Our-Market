using UnityEngine;

/// <summary>
/// Produce shelf. Authoritative stock lives in <see cref="Stock"/>; the
/// tomatoes under <c>displayPoint</c> are views rebuilt from it, so the
/// displayed count always equals the stock count.
///
/// Timing comes from the <see cref="ProximityZone"/> on the same GameObject
/// (Continuous; e.g. delay 0.15 s, interval 0.15 s): each tick moves one
/// accepted item from the player to the shelf via <see cref="ItemTransfer"/>.
/// </summary>
[RequireComponent(typeof(ProximityZone))]
public class TomatoShelf : MonoBehaviour
{
    [Tooltip("Stable ID for saves. Never change after release.")]
    [SerializeField] private string shelfId = "";

    [Header("Stock Settings")]
    [SerializeField] private int shelfCapacity = 20;

    [Tooltip("The only item this shelf accepts and displays.")]
    [SerializeField] private ItemDefinition acceptedItem;

    [Header("Display Settings")]
    [SerializeField] private Transform displayPoint;

    [SerializeField] private int tomatoesPerRow = 5;

    [Header("Tomato Arrangement")]
    [SerializeField] private float horizontalSpacing = 0.25f;
    [SerializeField] private float depthSpacing = 0.18f;
    [SerializeField] private float rowHeight = 0.22f;

    private ItemContainer stock;
    private readonly ItemViewList views = new ItemViewList();
    private ProximityZone zone;

    /// <summary>Authoritative shelf stock (customers will take from here).</summary>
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

    public int StoredTomatoes => Stock.Count;
    public string ShelfId => shelfId;

    /// <summary>The item this shelf holds and sells.</summary>
    public ItemDefinition AcceptedItem => acceptedItem;

    private void Awake()
    {
        zone = GetComponent<ProximityZone>();

        _ = Stock;

        if (acceptedItem == null)
            Debug.LogWarning("TomatoShelf has no acceptedItem assigned; it will not stock.", this);

        if (displayPoint == null)
            Debug.LogWarning("TomatoShelf has no displayPoint; stock will be invisible.", this);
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
        if (ItemTransfer.TryMove(player.Carried, Stock, acceptedItem))
        {
            Debug.Log(
                "Shelf stocked: " +
                Stock.Count + "/" + Stock.Capacity
            );
        }
    }

    private void OnStockChanged(ItemContainer container)
    {
        views.Sync(container.Items, displayPoint, DisplayPosition);
    }

    // Slanted display: unchanged layout formula from the original shelf.
    private Vector3 DisplayPosition(int index)
    {
        int columns = Mathf.Max(1, tomatoesPerRow);

        // Determine column and row.
        int column = index % columns;
        int row = index / columns;

        // Spread tomatoes evenly from left to right.
        float x = (column - (columns - 1) / 2f) * horizontalSpacing;

        // Each row moves backward by an equal amount.
        float z = row * depthSpacing;

        // Each row rises by an equal amount.
        float y = row * rowHeight;

        return new Vector3(x, y, z);
    }
}
