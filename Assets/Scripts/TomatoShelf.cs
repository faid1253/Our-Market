using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Produce shelf. Authoritative stock lives in <see cref="Stock"/>; the
/// tomatoes under <c>displayPoint</c> are views rebuilt from it, so the
/// displayed count always equals the stock count.
/// </summary>
[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public class TomatoShelf : MonoBehaviour
{
    [Header("Stock Settings")]
    [SerializeField] private int shelfCapacity = 20;
    [SerializeField] private float depositInterval = 0.15f;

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

    // Counts each player once, however many of their colliders overlap.
    private readonly PlayerZoneOccupancy occupancy = new PlayerZoneOccupancy();

    private readonly Dictionary<PlayerCarryStack, float> timers =
        new Dictionary<PlayerCarryStack, float>();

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

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;

        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        // Occupancy relies on OnTriggerStay every physics step; a sleeping
        // body could stop those callbacks.
        rb.sleepThreshold = 0f;

        _ = Stock;

        if (acceptedItem == null)
            Debug.LogWarning("TomatoShelf has no acceptedItem assigned; it will not stock.", this);

        if (displayPoint == null)
            Debug.LogWarning("TomatoShelf has no displayPoint; stock will be invisible.", this);
    }

    private void OnDestroy()
    {
        if (stock != null)
            stock.Changed -= OnStockChanged;

        views.Clear();
    }

    private void OnDisable()
    {
        // Unity re-sends OnTriggerEnter when the zone is re-enabled.
        occupancy.Clear();
        timers.Clear();
    }

    private void OnTriggerEnter(Collider other)
    {
        OnPlayerEntered(occupancy.AddCollider(other, Time.fixedTime));
    }

    private void OnTriggerStay(Collider other)
    {
        // Only refreshes the collider's "last seen" time; no gameplay here.
        OnPlayerEntered(occupancy.MarkSeen(other, Time.fixedTime));
    }

    private void OnPlayerEntered(PlayerCarryStack entered)
    {
        if (entered != null)
            timers[entered] = 0f;
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerCarryStack exited = occupancy.RemoveCollider(other);

        if (exited != null)
            timers.Remove(exited);
    }

    private void Update()
    {
        occupancy.PruneInvalid(Time.fixedTime, Time.fixedDeltaTime, OnPlayerPruned);

        // One timer step per player per frame, not per overlapping collider.
        IReadOnlyList<PlayerCarryStack> players = occupancy.Players;

        for (int i = 0; i < players.Count; i++)
        {
            PlayerCarryStack player = players[i];

            // Stop stocking when the player has nothing this shelf accepts
            // or when the shelf is full.
            if (acceptedItem == null || player.Carried.CountOf(acceptedItem) == 0 || Stock.IsFull)
                continue;

            float timer = timers[player] + Time.deltaTime;

            if (timer >= depositInterval)
            {
                if (ItemTransfer.TryMove(player.Carried, Stock, acceptedItem))
                {
                    Debug.Log(
                        "Shelf stocked: " +
                        Stock.Count + "/" + Stock.Capacity
                    );
                }

                timer -= depositInterval;

                // No catch-up bursts after a frame hitch.
                if (timer >= depositInterval)
                    timer = 0f;
            }

            timers[player] = timer;
        }
    }

    private void OnPlayerPruned(PlayerCarryStack player)
    {
        timers.Remove(player);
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
