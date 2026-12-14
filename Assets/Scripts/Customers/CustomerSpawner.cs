using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns customers once the market is open (spec §9.1) and only when a
/// display has real stock not already wanted by customers on their way, so
/// nobody is sent to an empty shelf.
///
/// Each customer picks one open display with unclaimed stock, weighted by
/// its <see cref="DisplayShelf.DemandWeight"/> (expansion spec §9), and
/// walks that display's approach path. Demand grows gently as departments
/// open: every extra open display shortens the spawn interval a little and
/// allows a little more traffic, within hard caps.
///
/// Opening gates are set by progression. Opening latches: once open, the
/// market stays open.
/// </summary>
public class CustomerSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CustomerController customerPrefab;
    [Tooltip("The starter (tomato) display; it also decides when the market first opens.")]
    [SerializeField] private DisplayShelf shelf;
    [Tooltip("Displays added by the expansion. Only open (built) ones get customers.")]
    [SerializeField] private List<DisplayShelf> additionalShelves = new List<DisplayShelf>();
    [SerializeField] private CheckoutQueue queue;

    [Header("Route (open floor waypoints)")]
    [SerializeField] private Transform spawnPoint;
    [Tooltip("Where customers stand at the starter shelf (used if that shelf has no spot of its own).")]
    [SerializeField] private Transform shelfSpot;
    [Tooltip("Random sideways spread at a shelf so customers don't overlap.")]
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

    [Header("Demand growth per extra open display")]
    [Tooltip("Spawn interval is divided by (1 + this × extra open displays).")]
    [Min(0f)] [SerializeField] private float intervalSpeedupPerDisplay = 0.12f;
    [Min(0.5f)] [SerializeField] private float minSpawnInterval = 2f;
    [Tooltip("One extra customer allowed per this many extra open displays.")]
    [Min(1)] [SerializeField] private int displaysPerExtraCustomer = 2;
    [Min(1)] [SerializeField] private int customerCap = 8;

    private readonly List<CustomerController> active = new List<CustomerController>();
    private readonly List<DisplayShelf> candidates = new List<DisplayShelf>();
    private readonly List<float> candidateWeights = new List<float>();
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
    public IReadOnlyList<DisplayShelf> AdditionalShelves => additionalShelves;

    /// <summary>Every display customers can shop at (starter first).</summary>
    public IEnumerable<DisplayShelf> AllShelves()
    {
        if (shelf != null) yield return shelf;
        foreach (DisplayShelf s in additionalShelves)
            if (s != null) yield return s;
    }

    public int OpenDisplayCount
    {
        get
        {
            int n = 0;
            foreach (DisplayShelf s in AllShelves())
                if (s.IsOpen) n++;
            return n;
        }
    }

    public float CurrentSpawnInterval =>
        Mathf.Max(minSpawnInterval, spawnInterval / (1f + intervalSpeedupPerDisplay * Mathf.Max(0, OpenDisplayCount - 1)));

    public int CurrentMaxCustomers =>
        Mathf.Min(customerCap, maxCustomers + Mathf.Max(0, OpenDisplayCount - 1) / displaysPerExtraCustomer);

    private void OnEnable()
    {
        spawnTimer = firstSpawnDelay;
    }

    private void Update()
    {
        if (!IsOpen)
        {
            // Any open display with stock opens the market (not only the
            // tomato shelf: after a reload it may be empty while others are full).
            int stocked = 0;
            foreach (DisplayShelf s in AllShelves())
                if (s.IsOpen) stocked += s.Stock.Count;
            IsOpen = shopBuilt && gardenBuilt && shelfBuilt && checkoutBuilt &&
                     shelf != null && stocked >= minStockToOpen;

            if (IsOpen)
                Debug.Log("Market open: customers will start arriving.");

            return;
        }

        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f)
            return;

        if (active.Count >= CurrentMaxCustomers)
            return; // keep the timer expired; spawn as soon as possible

        DisplayShelf target = PickShelf();
        if (target == null)
            return;

        Spawn(target);
        spawnTimer = CurrentSpawnInterval;
    }

    // Stock on a display minus what customers heading there still want.
    public int UnclaimedStock(DisplayShelf display)
    {
        if (display == null)
            return 0;

        int wanted = 0;
        for (int i = 0; i < active.Count; i++)
        {
            CustomerController c = active[i];
            if (c != null && c.Shelf == display &&
                (c.State == CustomerState.WalkToShelf || c.State == CustomerState.TakeStock))
                wanted += c.Held.FreeSpace;
        }

        return display.Stock.Count - wanted;
    }

    private DisplayShelf PickShelf()
    {
        candidates.Clear();
        candidateWeights.Clear();
        float total = 0f;

        foreach (DisplayShelf s in AllShelves())
        {
            if (!s.IsOpen || s.DemandWeight <= 0f || UnclaimedStock(s) <= 0)
                continue;
            if (s != shelf && s.CustomerSpot == null)
                continue; // no place to stand: misconfigured, skip safely

            candidates.Add(s);
            candidateWeights.Add(s.DemandWeight);
            total += s.DemandWeight;
        }

        if (candidates.Count == 0)
            return null;

        float roll = Random.Range(0f, total);
        for (int i = 0; i < candidates.Count; i++)
        {
            roll -= candidateWeights[i];
            if (roll <= 0f)
                return candidates[i];
        }

        return candidates[candidates.Count - 1];
    }

    private void Spawn(DisplayShelf target)
    {
        Transform spot = target.CustomerSpot != null ? target.CustomerSpot : shelfSpot;

        if (customerPrefab == null || spawnPoint == null || spot == null || queue == null)
        {
            Debug.LogWarning("CustomerSpawner is missing references.", this);
            enabled = false;
            return;
        }

        CustomerController customer = Instantiate(customerPrefab, spawnPoint.position, spawnPoint.rotation);
        customer.name = "Customer " + (++spawnedTotal);

        Vector3 standAt = spot.position + spot.right * Random.Range(-shelfSpread, shelfSpread);
        int maxWant = Mathf.Min(maxItemsWanted, target.MaxPerCustomer);
        int want = Mathf.Min(Random.Range(minItemsWanted, maxWant + 1), Mathf.Max(1, UnclaimedStock(target)));

        Vector3[] toShelf = Route(target.ApproachPath, standAt);
        Vector3[] toQueue = Route(target.LeavePath, null);

        var exits = new Vector3[exitWaypoints != null ? exitWaypoints.Length : 0];
        for (int i = 0; i < exits.Length; i++)
            exits[i] = exitWaypoints[i].position;

        Vector3 facing = target.CustomerSpot != null ? target.CustomerSpot.forward : Vector3.forward;

        customer.Initialize(target, toShelf, facing, toQueue, queue, exits, want);
        customer.Despawned += OnDespawned;
        active.Add(customer);
    }

    private static Vector3[] Route(Transform[] waypoints, Vector3? last)
    {
        List<Vector3> points = new List<Vector3>();
        if (waypoints != null)
            foreach (Transform t in waypoints)
                if (t != null)
                    points.Add(t.position);
        if (last.HasValue)
            points.Add(last.Value);
        return points.ToArray();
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
