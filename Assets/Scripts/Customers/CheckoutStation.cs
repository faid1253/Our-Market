using UnityEngine;

/// <summary>
/// Checkout counter, proximity only (spec §9.2):
///   - Each genuine new player entry (ProximityZone in EnterOnce mode)
///     serves at most ONE customer: the one standing at the front of the
///     line at that moment. Nobody ready → the entry is spent, nothing queued.
///   - Staying inside serves nobody else; exit and re-enter for the next.
///   - The claimed transaction finishes on its own timer even if the
///     player leaves. Money is credited exactly once, on completion.
/// </summary>
[RequireComponent(typeof(ProximityZone))]
public class CheckoutStation : MonoBehaviour
{
    [SerializeField] private CheckoutQueue queue;
    [SerializeField] private MarketEconomy economy;

    [Tooltip("Seconds from claiming a customer to payment (register animation time).")]
    [Min(0f)] [SerializeField] private float transactionDuration = 0.6f;

    [Tooltip("Where '+$' feedback appears (e.g. above the register).")]
    [SerializeField] private Transform feedbackPoint;

    private ProximityZone zone;
    private CustomerController current;
    private float transactionTimer;

    public int TransactionsCompleted { get; private set; }
    public bool IsBusy => current != null;

    private void Awake()
    {
        zone = GetComponent<ProximityZone>();

        if (zone.Mode != ProximityMode.EnterOnce)
            Debug.LogWarning("CheckoutStation expects its ProximityZone in EnterOnce mode.", this);

        if (queue == null || economy == null)
            Debug.LogWarning("CheckoutStation needs a queue and an economy.", this);
    }

    private void OnEnable()
    {
        if (zone == null)
            zone = GetComponent<ProximityZone>();

        zone.Activated += OnPlayerEntered;
    }

    private void OnDisable()
    {
        zone.Activated -= OnPlayerEntered;
    }

    private void OnPlayerEntered(PlayerCarryStack player)
    {
        if (current != null || queue == null)
            return; // a sale is already running; this entry serves nobody

        CustomerController head = queue.Head;
        if (head == null || !head.BeginCheckout())
            return; // nobody ready right now; nothing is remembered

        current = head;
        transactionTimer = transactionDuration;
    }

    private void Update()
    {
        if (current == null)
            return;

        transactionTimer -= Time.deltaTime;
        if (transactionTimer > 0f)
            return;

        CustomerController customer = current;
        current = null; // clear first: completion can run only once

        if (customer == null)
            return; // customer object vanished; no payment without a buyer

        int price = customer.PurchaseValue;
        int items = customer.Held.Count;

        if (price > 0 && economy != null)
            economy.Wallet.TryAdd(price);

        customer.CompleteCheckout();
        TransactionsCompleted++;

        Debug.Log("Sold " + items + " for $" + price + ". Money: $" + (economy != null ? economy.Wallet.Money : 0));

        Vector3 at = feedbackPoint != null ? feedbackPoint.position : transform.position + Vector3.up * 2f;
        FloatingText.Spawn(at, "+$" + price, new Color(1f, 0.85f, 0.2f));
    }
}
