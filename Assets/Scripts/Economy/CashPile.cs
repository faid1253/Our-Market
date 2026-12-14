using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Customer payments waiting on the counter (owner decision 2026-12-14).
/// <see cref="Amount"/> is authoritative uncollected money: it is NOT in the
/// wallet yet. The player collects it by standing in this pile's
/// ProximityZone (Continuous): each tick moves one bundle from the pile into
/// the wallet, and a bill flies to the player. Money is moved atomically
/// (removed from the pile only if the wallet accepted it), so it can never
/// be lost or counted twice.
///
/// Visuals: one bill per <see cref="valuePerBill"/> dollars (rounded up),
/// stacked in a small grid on <see cref="stackPoint"/>, capped at
/// <see cref="maxVisibleBills"/>.
/// </summary>
[RequireComponent(typeof(ProximityZone))]
public class CashPile : MonoBehaviour
{
    [SerializeField] private MarketEconomy economy;

    [Header("Visuals")]
    [Tooltip("Unit-scaled point on the counter top where bills stack.")]
    [SerializeField] private Transform stackPoint;
    [SerializeField] private GameObject billPrefab;
    [Min(1)] [SerializeField] private int valuePerBill = 5;
    [Min(1)] [SerializeField] private int maxVisibleBills = 40;
    [SerializeField] private Vector2 gridSpacing = new Vector2(0.36f, 0.2f);
    [SerializeField] private float billHeight = 0.045f;

    [Header("Collection")]
    [Tooltip("Ticks to empty a large pile; a tick always takes at least one bill.")]
    [Min(1)] [SerializeField] private int ticksToEmpty = 20;
    [SerializeField] private float flyDuration = 0.25f;

    private ProximityZone zone;
    private int sweepTotal; // feedback only: money taken since the pile was last emptied
    private readonly List<GameObject> bills = new List<GameObject>();
    private readonly List<FlyingBill> flying = new List<FlyingBill>();

    private struct FlyingBill
    {
        public Transform Bill;
        public Vector3 From;
        public Transform To;
        public float Age;
    }

    public int Amount { get; private set; }
    public int TotalCollected { get; private set; }
    public event Action<CashPile> Changed;

    private void Awake()
    {
        zone = GetComponent<ProximityZone>();

        if (economy == null)
            Debug.LogWarning("CashPile has no economy; cash cannot be collected.", this);
    }

    private void OnEnable()
    {
        if (zone == null)
            zone = GetComponent<ProximityZone>();

        zone.Ticked += Collect;
        zone.TickCondition = CanCollect;
    }

    private void OnDisable()
    {
        zone.Ticked -= Collect;

        if (zone.TickCondition == (Func<PlayerCarryStack, bool>)CanCollect)
            zone.TickCondition = null;
    }

    /// <summary>Adds a payment to the pile (called by checkout).</summary>
    public void Deposit(int amount)
    {
        if (amount <= 0 || Amount > int.MaxValue - amount)
            return;

        Amount += amount;
        SyncBills();
        Changed?.Invoke(this);
    }

    /// <summary>For save/load (Phase 7).</summary>
    public void Restore(int amount)
    {
        Amount = Mathf.Max(0, amount);
        SyncBills();
        Changed?.Invoke(this);
    }

    private bool CanCollect(PlayerCarryStack player)
    {
        return Amount > 0 && economy != null;
    }

    private void Collect(PlayerCarryStack player)
    {
        int bundle = Mathf.Max(valuePerBill, Mathf.CeilToInt(Amount / (float)ticksToEmpty));
        int take = Mathf.Min(bundle, Amount);

        if (take <= 0 || !economy.Wallet.TryAdd(take))
            return; // wallet refused: the money stays on the counter

        Amount -= take;
        TotalCollected += take;

        Vector3 from = bills.Count > 0 ? bills[bills.Count - 1].transform.position : stackPoint.position;
        SyncBills();
        LaunchBill(from, player.transform);
        GameAudio.Play(GameSfx.CashCollect, 1f + Mathf.Min(0.3f, TotalCollected * 0.002f));
        sweepTotal += take;
        if (Amount == 0)
        {
            // One "+$N" for the whole pile swept up.
            FloatingText.Spawn(player.transform.position + Vector3.up * 2.6f, "+$" + sweepTotal, new Color(1f, 0.85f, 0.2f), 1.1f);
            sweepTotal = 0;
        }
        Changed?.Invoke(this);
    }

    private void Update()
    {
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            FlyingBill f = flying[i];
            f.Age += Time.deltaTime;
            float t = Mathf.Clamp01(f.Age / flyDuration);

            if (f.Bill == null || f.To == null || t >= 1f)
            {
                if (f.Bill != null) Destroy(f.Bill.gameObject);
                flying.RemoveAt(i);
                continue;
            }

            Vector3 to = f.To.position + Vector3.up * 1.2f;
            Vector3 p = Vector3.Lerp(f.From, to, t);
            p.y += Mathf.Sin(t * Mathf.PI) * 0.6f;
            f.Bill.position = p;
            f.Bill.localScale = Vector3.one * Mathf.Lerp(1f, 0.5f, t);
            flying[i] = f;
        }
    }

    private void LaunchBill(Vector3 from, Transform to)
    {
        if (billPrefab == null)
            return;

        GameObject bill = Instantiate(billPrefab, from, stackPoint != null ? stackPoint.rotation : Quaternion.identity);
        flying.Add(new FlyingBill { Bill = bill.transform, From = from, To = to, Age = 0f });
    }

    private void SyncBills()
    {
        if (stackPoint == null || billPrefab == null)
            return;

        int want = Mathf.Min(maxVisibleBills, (Amount + valuePerBill - 1) / valuePerBill);

        while (bills.Count > want)
        {
            int last = bills.Count - 1;
            if (bills[last] != null) Destroy(bills[last]);
            bills.RemoveAt(last);
        }

        while (bills.Count < want)
        {
            GameObject bill = Instantiate(billPrefab, stackPoint);
            bill.transform.localPosition = BillPosition(bills.Count);
            bill.transform.localRotation = Quaternion.Euler(0f, (bills.Count % 3 - 1) * 6f, 0f);
            bills.Add(bill);
        }
    }

    // 2 x 2 grid, then the next layer on top.
    private Vector3 BillPosition(int index)
    {
        int col = index % 2;
        int row = (index / 2) % 2;
        int layer = index / 4;
        return new Vector3((col - 0.5f) * gridSpacing.x, layer * billHeight, (row - 0.5f) * gridSpacing.y);
    }

    private void OnDestroy()
    {
        foreach (GameObject b in bills)
            if (b != null) Destroy(b);
        foreach (FlyingBill f in flying)
            if (f.Bill != null) Destroy(f.Bill.gameObject);
        bills.Clear();
        flying.Clear();
    }
}
