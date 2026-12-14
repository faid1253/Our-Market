using UnityEngine;

/// <summary>
/// Checkout counter, proximity only (spec §9.2, owner decision 2026-12-14):
///   - While a player stands in the zone, the customer at the front of the
///     line is served as soon as they are ready, one transaction at a time,
///     in queue order — no exit/re-entry needed between customers.
///   - A transaction that has started finishes on its own timer even if the
///     player leaves; no new transaction starts while nobody is in the zone.
///   - Payment is put on the counter as a <see cref="CashPile"/> exactly
///     once, on completion. It reaches the balance only when the player
///     collects it.
/// The ProximityZone's mode does not matter: only its occupancy is used.
/// </summary>
[RequireComponent(typeof(ProximityZone))]
public class CheckoutStation : MonoBehaviour
{
    [SerializeField] private CheckoutQueue queue;

    [Tooltip("Where payments are placed for the player to collect.")]
    [SerializeField] private CashPile cashPile;

    [Tooltip("Seconds from claiming a customer to payment (register animation time).")]
    [Min(0f)] [SerializeField] private float transactionDuration = 0.6f;

    [Tooltip("Where '+$' feedback appears (e.g. above the register).")]
    [SerializeField] private Transform feedbackPoint;

    private ProximityZone zone;
    private CustomerController current;
    private float transactionTimer;

    public int TransactionsCompleted { get; private set; }
    public bool IsBusy => current != null;
    public bool IsStaffed => zone != null && zone.Players.Count > 0;

    private void Awake()
    {
        zone = GetComponent<ProximityZone>();

        if (queue == null || cashPile == null)
            Debug.LogWarning("CheckoutStation needs a queue and a cash pile.", this);
    }

    private void Update()
    {
        if (current == null)
            TryStartTransaction();

        if (current != null)
            UpdateTransaction();
    }

    private void TryStartTransaction()
    {
        if (queue == null || !IsStaffed)
            return;

        CustomerController head = queue.Head;
        if (head == null || !head.BeginCheckout())
            return; // nobody at the front yet; checked again next frame

        current = head;
        transactionTimer = transactionDuration;
    }

    private void UpdateTransaction()
    {
        transactionTimer -= Time.deltaTime;
        if (transactionTimer > 0f)
            return;

        CustomerController customer = current;
        current = null; // clear first: completion can run only once

        if (customer == null)
            return; // customer object vanished; no payment without a buyer

        int price = customer.PurchaseValue;
        int items = customer.Held.Count;

        if (price > 0 && cashPile != null)
            cashPile.Deposit(price);

        customer.CompleteCheckout();
        TransactionsCompleted++;
        GameAudio.Play(GameSfx.Sale);

        Debug.Log("Sold " + items + " for $" + price + ". Cash on counter: $" + (cashPile != null ? cashPile.Amount : 0));

        Vector3 at = feedbackPoint != null ? feedbackPoint.position : transform.position + Vector3.up * 2f;
        FloatingText.Spawn(at, "+$" + price, new Color(1f, 0.85f, 0.2f));
    }
}
