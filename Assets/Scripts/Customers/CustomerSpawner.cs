using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns customers once the market is open (spec §9.1) and only when
/// there is real shelf stock not already wanted by customers on their way,
/// so nobody is sent to an empty shelf.
///
/// Opening gates are Inspector flags for now; construction (Phase 4/5)
/// will drive them. Opening latches: once open, the market stays open.
/// </summary>
public class CustomerSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CustomerController customerPrefab;
    [SerializeField] private TomatoShelf shelf;
    [SerializeField] private CheckoutQueue queue;

    [Header("Route (open floor waypoints)")]
    [SerializeField] private Transform spawnPoint;
    [Tooltip("Where customers stand to take stock (in front of the shelf).")]
    [SerializeField] private Transform shelfSpot;
    [Tooltip("Random sideways spread at the shelf so customers don't overlap.")]
    [SerializeField] private float shelfSpread = 0.6f;
    [SerializeField] private Transform[] exitWaypoints;

    [Header("Opening gates")]
    [SerializeField] private bool shopBuilt = true;
    [SerializeField] private bool gardenBuilt = true;
    [SerializeField] private bool shelfBuilt = true;
    [SerializeField] private bool checkoutBuilt = true;
    [Min(1)] [SerializeField] private int minStockToOpen = 1;

    [Header("Pacing")]
    [Min(0.1f)] [SerializeField] private float firstSpawnDelay = 1f;
    [Min(0.1f)] [SerializeField] private float spawnInterval = 4f;
    [Min(1)] [SerializeField] private int maxCustomers = 4;
    [Min(1)] [SerializeField] private int minItemsWanted = 1;
    [Min(1)] [SerializeField] private int maxItemsWanted = 2;

    private readonly List<CustomerController> active = new List<CustomerController>();
    private float spawnTimer;
    private int spawnedTotal;

    public bool IsOpen { get; private set; }

    /// <summary>Set by progression as the required structures are built.</summary>
    public void SetGates(bool shop, bool garden, bool shelfReady, bool checkout)
    {
        shopBuilt = shop;
        gardenBuilt = garden;
        shelfBuilt = shelfReady;
        checkoutBuilt = checkout;
    }
    public IReadOnlyList<CustomerController> ActiveCustomers => active;

    private void OnEnable()
    {
        spawnTimer = firstSpawnDelay;
    }

    private void Update()
    {
        if (!IsOpen)
        {
            IsOpen = shopBuilt && gardenBuilt && shelfBuilt && checkoutBuilt &&
                     shelf != null && shelf.Stock.Count >= minStockToOpen;

            if (IsOpen)
                Debug.Log("Market open: customers will start arriving.");

            return;
        }

        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f)
            return;

        if (active.Count >= maxCustomers || UnclaimedStock() <= 0)
            return; // keep the timer expired; spawn as soon as possible

        Spawn();
        spawnTimer = spawnInterval;
    }

    // Shelf stock minus what customers walking to the shelf still want.
    private int UnclaimedStock()
    {
        int wanted = 0;
        for (int i = 0; i < active.Count; i++)
        {
            CustomerController c = active[i];
            if (c != null && (c.State == CustomerState.WalkToShelf || c.State == CustomerState.TakeStock))
                wanted += c.Held.FreeSpace;
        }

        return shelf.Stock.Count - wanted;
    }

    private void Spawn()
    {
        if (customerPrefab == null || spawnPoint == null || shelfSpot == null || queue == null)
        {
            Debug.LogWarning("CustomerSpawner is missing references.", this);
            enabled = false;
            return;
        }

        CustomerController customer = Instantiate(customerPrefab, spawnPoint.position, spawnPoint.rotation);
        customer.name = "Customer " + (++spawnedTotal);

        Vector3 spot = shelfSpot.position + shelfSpot.right * Random.Range(-shelfSpread, shelfSpread);
        int want = Mathf.Min(Random.Range(minItemsWanted, maxItemsWanted + 1), Mathf.Max(1, UnclaimedStock()));

        var exits = new Vector3[exitWaypoints != null ? exitWaypoints.Length : 0];
        for (int i = 0; i < exits.Length; i++)
            exits[i] = exitWaypoints[i].position;

        customer.Initialize(shelf, spot, queue, exits, want);
        customer.Despawned += OnDespawned;
        active.Add(customer);
    }

    private void OnDespawned(CustomerController customer)
    {
        customer.Despawned -= OnDespawned;
        active.Remove(customer);
    }

    private void OnDisable()
    {
        for (int i = 0; i < active.Count; i++)
            if (active[i] != null)
                active[i].Despawned -= OnDespawned;

        active.Clear();
    }
}
