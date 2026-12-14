using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A coop or pasture with its animals, feed trough and output tray
/// (expansion spec §6). Welfare-friendly, non-graphic abstraction:
///
///   - Feed arrives only as real items moved from a carrier into
///     <see cref="Trough"/> (player stands in <c>feedZone</c>).
///   - An animal starts a production cycle only if feed is available and
///     the output tray has room for everything already in production plus
///     this one. Starting a cycle eats one feed "portion": when no portions
///     are left, one trough item is opened (consumed) and gives
///     cyclesPerFeed portions. No feed → no cycle → no free products.
///   - At the end of the cycle exactly one product is created in
///     <see cref="Output"/>; room was reserved, so nothing is lost.
///   - Products wait in the tray until collected (player stands in
///     <c>collectZone</c>).
/// Animals wander only inside <c>bounds</c>. Visual states never change
/// the logic.
/// </summary>
public class AnimalPen : MonoBehaviour
{
    [Tooltip("Stable ID for saves. Never change after release.")]
    [SerializeField] private string penId = "";
    [SerializeField] private string displayName = "";
    [SerializeField] private AnimalDefinition species;
    [Min(1)] [SerializeField] private int animalCount = 2;

    [Header("Buffers")]
    [Min(1)] [SerializeField] private int troughCapacity = 6;
    [Min(1)] [SerializeField] private int outputCapacity = 6;

    [Header("Proximity (players only)")]
    [SerializeField] private ProximityZone feedZone;
    [SerializeField] private ProximityZone collectZone;

    [Header("Places")]
    [Tooltip("Animals stay inside this box (local X/Z size, centred on this transform's position).")]
    [SerializeField] private Vector2 bounds = new Vector2(4f, 3f);
    [SerializeField] private Transform troughPoint;
    [Tooltip("Where animals stand to eat.")]
    [SerializeField] private Transform eatSpot;
    [SerializeField] private Transform outputPoint;
    [SerializeField] private int outputColumns = 3;
    [SerializeField] private float outputSpacing = 0.25f;
    [SerializeField] private float troughSpacing = 0.4f;
    [SerializeField] private StationIndicator indicator;

    private ItemContainer trough;
    private ItemContainer output;
    private readonly ItemViewList troughViews = new ItemViewList();
    private readonly ItemViewList outputViews = new ItemViewList();
    private float[] cycle;              // seconds into the current cycle; < 0 = not producing
    private readonly List<AnimalAgent> agents = new List<AnimalAgent>();

    public string PenId => penId;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public AnimalDefinition Species => species;
    public int AnimalCount => animalCount;
    public int FeedPortions { get; private set; }
    public int ProducedTotal { get; private set; }
    public Vector2 Bounds => bounds;
    public Vector3 EatPosition => eatSpot != null ? eatSpot.position : transform.position;

    public ItemContainer Trough
    {
        get
        {
            if (trough == null)
            {
                trough = new ItemContainer(name + " trough", troughCapacity, species != null ? species.FeedItem : null);
                trough.Changed += c => troughViews.Sync(c.Items, troughPoint, TroughPosition);
            }
            return trough;
        }
    }

    public ItemContainer Output
    {
        get
        {
            if (output == null)
            {
                output = new ItemContainer(name + " output", outputCapacity, species != null ? species.ProducedItem : null);
                output.Changed += c => outputViews.Sync(c.Items, outputPoint, OutputPosition);
            }
            return output;
        }
    }

    /// <summary>Feed available for new cycles (open portions + unopened items).</summary>
    public bool HasFeed => FeedPortions > 0 || (species != null && Trough.CountOf(species.FeedItem) > 0);

    public int CyclesInProgress
    {
        get
        {
            int n = 0;
            EnsureCycles();
            foreach (float c in cycle) if (c >= 0f) n++;
            return n;
        }
    }

    /// <summary>Seconds into animal i's cycle, or -1 when it is not producing.</summary>
    public float CycleOf(int i)
    {
        EnsureCycles();
        return i >= 0 && i < cycle.Length ? cycle[i] : -1f;
    }

    public event Action<AnimalPen> Produced;

    private void Awake()
    {
        _ = Trough;
        _ = Output;
        EnsureCycles();

        if (species == null)
            Debug.LogWarning("AnimalPen has no species.", this);
    }

    private void Start()
    {
        SpawnAnimals();
    }

    private void EnsureCycles()
    {
        if (cycle != null && cycle.Length == animalCount) return;
        cycle = new float[animalCount];
        for (int i = 0; i < cycle.Length; i++) cycle[i] = -1f;
    }

    private void OnEnable()
    {
        if (feedZone != null) { feedZone.Ticked += OnFeedTick; feedZone.TickCondition = CanFeed; }
        if (collectZone != null) { collectZone.Ticked += OnCollectTick; collectZone.TickCondition = CanCollect; }
    }

    private void OnDisable()
    {
        if (feedZone != null)
        {
            feedZone.Ticked -= OnFeedTick;
            if (feedZone.TickCondition == (Func<PlayerCarryStack, bool>)CanFeed) feedZone.TickCondition = null;
        }
        if (collectZone != null)
        {
            collectZone.Ticked -= OnCollectTick;
            if (collectZone.TickCondition == (Func<PlayerCarryStack, bool>)CanCollect) collectZone.TickCondition = null;
        }
    }

    private void OnDestroy()
    {
        troughViews.Clear();
        outputViews.Clear();
    }

    // ---------------- transfers ----------------

    public bool TryFeedFrom(ItemContainer source)
    {
        return species != null && source != null && ItemTransfer.TryMove(source, Trough, species.FeedItem);
    }

    public bool TryCollectInto(ItemContainer destination)
    {
        return species != null && destination != null && ItemTransfer.TryMove(Output, destination, species.ProducedItem);
    }

    private bool CanFeed(PlayerCarryStack p) => species != null && p.Carried.CountOf(species.FeedItem) > 0 && !Trough.IsFull;
    private void OnFeedTick(PlayerCarryStack p) => TryFeedFrom(p.Carried);
    private bool CanCollect(PlayerCarryStack p) => !Output.IsEmpty && p.Carried.CanAccept(Output.Top);
    private void OnCollectTick(PlayerCarryStack p) => TryCollectInto(p.Carried);

    // ---------------- simulation ----------------

    private void Update()
    {
        Advance(Time.deltaTime);
        RefreshIndicator();
    }

    /// <summary>Runs the pen for <paramref name="deltaTime"/> seconds (also offline catch-up, in steps).</summary>
    public void Advance(float deltaTime)
    {
        if (species == null) return;
        EnsureCycles();

        float step = Mathf.Max(0f, deltaTime);
        for (int i = 0; i < cycle.Length; i++)
        {
            if (cycle[i] < 0f)
            {
                TryStartCycle(i);
                continue;
            }

            cycle[i] += step;
            if (cycle[i] >= species.ProductionSeconds)
            {
                cycle[i] = -1f; // clear first: one product per cycle
                if (ItemTransfer.TryProduce(Output, species.ProducedItem))
                {
                    ProducedTotal++;
                    if (Application.isPlaying) GameAudio.Play(GameSfx.AnimalProduce, UnityEngine.Random.Range(0.9f, 1.1f));
                    Produced?.Invoke(this);
                }
                else
                {
                    Debug.LogWarning("AnimalPen " + penId + ": output full at completion (should be reserved).", this);
                }
                TryStartCycle(i);
            }
        }
    }

    private bool TryStartCycle(int i)
    {
        if (Output.FreeSpace <= CyclesInProgress)
            return false; // every cycle in progress already has a reserved slot

        if (FeedPortions <= 0)
        {
            if (!ItemTransfer.TryConsume(Trough, species.FeedItem))
                return false; // hungry
            FeedPortions += species.CyclesPerFeed;
        }

        FeedPortions--;
        cycle[i] = 0f;
        return true;
    }

    // ---------------- save / load ----------------

    public float[] CycleSnapshot()
    {
        EnsureCycles();
        return (float[])cycle.Clone();
    }

    /// <summary>Restores saved state onto the fresh pen (load path). Items are created once.</summary>
    public void RestoreSaved(IList<ItemDefinition> troughItems, int portions, float[] cycles, IList<ItemDefinition> outputItems)
    {
        EnsureCycles();
        foreach (ItemDefinition item in troughItems)
            if (item != null && !ItemTransfer.TryProduce(Trough, item)) break;
        foreach (ItemDefinition item in outputItems)
            if (item != null && !ItemTransfer.TryProduce(Output, item)) break;

        FeedPortions = Mathf.Clamp(portions, 0, species != null ? species.CyclesPerFeed : 0);

        // A cycle in progress already owns its portion and a reserved tray slot;
        // keep only as many as the tray can still take.
        int free = Output.FreeSpace;
        for (int i = 0; i < cycle.Length; i++)
        {
            float c = cycles != null && i < cycles.Length ? cycles[i] : -1f;
            if (c >= 0f && free > 0 && species != null)
            {
                cycle[i] = Mathf.Min(c, species.ProductionSeconds * 0.999f);
                free--;
            }
            else
            {
                cycle[i] = -1f;
            }
        }
    }

    // ---------------- visuals ----------------

    private void SpawnAnimals()
    {
        if (species == null || agents.Count > 0) return;
        for (int i = 0; i < animalCount; i++)
        {
            GameObject go = new GameObject(species.DisplayName + " " + (i + 1));
            go.transform.SetParent(transform, false);
            Vector2 r = new Vector2(UnityEngine.Random.Range(-0.4f, 0.4f) * bounds.x, UnityEngine.Random.Range(-0.4f, 0.4f) * bounds.y);
            go.transform.position = transform.position + new Vector3(r.x, 0f, r.y);
            AnimalAgent agent = go.AddComponent<AnimalAgent>();
            agent.Init(this, i);
            agents.Add(agent);
        }
    }

    /// <summary>Clamps a world point into the pen's walkable box.</summary>
    public Vector3 ClampInside(Vector3 world, float margin)
    {
        Vector3 local = world - transform.position;
        float hx = Mathf.Max(0f, bounds.x * 0.5f - margin);
        float hz = Mathf.Max(0f, bounds.y * 0.5f - margin);
        local.x = Mathf.Clamp(local.x, -hx, hx);
        local.z = Mathf.Clamp(local.z, -hz, hz);
        local.y = 0f;
        return transform.position + local;
    }

    public Vector3 RandomPointInside(float margin)
    {
        Vector3 p = transform.position + new Vector3(
            UnityEngine.Random.Range(-0.5f, 0.5f) * bounds.x, 0f,
            UnityEngine.Random.Range(-0.5f, 0.5f) * bounds.y);
        return ClampInside(p, margin);
    }

    private Vector3 TroughPosition(int i) => new Vector3((i % 3 - 1) * troughSpacing, (i / 3) * 0.3f, 0f);

    private Vector3 OutputPosition(int i)
    {
        int cols = Mathf.Max(1, outputColumns);
        int perLayer = cols * 2;
        int layer = i / perLayer, inLayer = i % perLayer;
        return new Vector3((inLayer % cols - (cols - 1) / 2f) * outputSpacing, layer * 0.22f, (inLayer / cols) * outputSpacing);
    }

    private void RefreshIndicator()
    {
        if (indicator == null || species == null) return;

        string product = species.ProducedItem != null ? species.ProducedItem.DisplayName.ToLowerInvariant() : "items";
        string feed = species.FeedItem != null ? species.FeedItem.DisplayName.ToLowerInvariant() : "feed";
        int producing = CyclesInProgress;
        string ready = Output.Count > 0 ? "\n<b>" + Output.Count + " " + product + " ready</b>" : "";

        if (producing == 0 && !HasFeed)
            indicator.Set("Hungry! Bring " + feed + ready, -1f, new Color(0.85f, 0.25f, 0.15f));
        else if (producing == 0 && Output.IsFull)
            indicator.Set("Tray full! Collect " + product + ready, -1f, new Color(0.85f, 0.45f, 0.1f));
        else
        {
            float best = 0f;
            EnsureCycles();
            foreach (float c in cycle) if (c >= 0f) best = Mathf.Max(best, c / species.ProductionSeconds);
            int bags = Trough.Count;
            indicator.Set("Fed: " + FeedPortions + " meals + " + bags + " " + feed + ready,
                producing > 0 ? best : -1f, new Color(0.3f, 0.2f, 0.1f));
        }
    }
}
