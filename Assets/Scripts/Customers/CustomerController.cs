using System;
using System.Collections.Generic;
using UnityEngine;

public enum CustomerState
{
    WalkToShelf,
    TakeStock,
    WalkToQueue,
    WaitInQueue,
    Checkout,
    Exit,
    Done
}

/// <summary>
/// One customer: walk to a display → take real shelf stock → walk to the
/// queue → wait → checkout (started by <see cref="CheckoutStation"/>) →
/// exit → despawn. Movement follows waypoints laid out over open floor
/// (no NavMesh yet): the shelf's approach path, its spot, then its leave
/// path and the queue entry. Purchased items are real items moved from the
/// shelf's container into <see cref="Held"/>.
/// </summary>
public class CustomerController : MonoBehaviour
{
    [SerializeField] private Transform holdPoint;
    [SerializeField] private float walkSpeed = 2.2f;
    [SerializeField] private float turnSpeed = 720f;
    [SerializeField] private float takeInterval = 0.35f;
    [Tooltip("Seconds to wait at an empty shelf before giving up.")]
    [SerializeField] private float patience = 6f;

    private const float ArriveDistance = 0.05f;

    private readonly Queue<Vector3> path = new Queue<Vector3>();
    private readonly ItemViewList heldViews = new ItemViewList();

    private DisplayShelf shelf;
    private CheckoutQueue queue;
    private Vector3[] exitPath;
    private Vector3[] toQueuePath;
    private Vector3 shelfFacing = Vector3.forward;
    private int wantCount;
    private float stateTimer;
    private float takeTimer;

    public CustomerState State { get; private set; } = CustomerState.WalkToShelf;
    public ItemContainer Held { get; private set; }
    public DisplayShelf Shelf => shelf;

    /// <summary>True when standing at the front of the line, ready to be served.</summary>
    public bool IsReadyForCheckout =>
        State == CustomerState.WaitInQueue && queue != null && queue.Head == this && path.Count == 0;

    /// <summary>Sale value of what this customer is buying.</summary>
    public int PurchaseValue
    {
        get
        {
            int total = 0;
            if (Held == null) return 0;
            for (int i = 0; i < Held.Items.Count; i++)
                total += Held.Items[i].SaleValue;
            return total;
        }
    }

    public event Action<CustomerController> Despawned;

    /// <param name="toShelf">Waypoints ending at the spot in front of the shelf.</param>
    /// <param name="facing">Direction to face while taking stock.</param>
    /// <param name="toQueue">Waypoints walked after shopping, before the queue entry.</param>
    public void Initialize(DisplayShelf targetShelf, Vector3[] toShelf, Vector3 facing, Vector3[] toQueue,
        CheckoutQueue checkoutQueue, Vector3[] exitWaypoints, int itemsWanted)
    {
        shelf = targetShelf;
        queue = checkoutQueue;
        exitPath = exitWaypoints ?? new Vector3[0];
        toQueuePath = toQueue ?? new Vector3[0];
        shelfFacing = facing.sqrMagnitude > 0.0001f ? facing : Vector3.forward;
        wantCount = Mathf.Max(1, itemsWanted);

        Held = new ItemContainer(name + " basket", wantCount, shelf != null ? shelf.AcceptedItem : null);
        Held.Changed += OnHeldChanged;

        path.Clear();
        if (toShelf != null)
            foreach (Vector3 p in toShelf)
                path.Enqueue(p);
        SetState(CustomerState.WalkToShelf);
    }

    /// <summary>Called by the checkout station when it claims this customer.</summary>
    public bool BeginCheckout()
    {
        if (!IsReadyForCheckout)
            return false;

        SetState(CustomerState.Checkout);
        return true;
    }

    /// <summary>Called by the checkout station after payment is recorded.</summary>
    public void CompleteCheckout()
    {
        if (State != CustomerState.Checkout)
            return;

        LeaveStore();
    }

    private void Update()
    {
        switch (State)
        {
            case CustomerState.WalkToShelf:
                if (FollowPath())
                    SetState(CustomerState.TakeStock);
                break;

            case CustomerState.TakeStock:
                UpdateTakeStock();
                break;

            case CustomerState.WalkToQueue:
            case CustomerState.WaitInQueue:
                UpdateQueue();
                break;

            case CustomerState.Exit:
                if (FollowPath())
                {
                    SetState(CustomerState.Done);
                    Destroy(gameObject);
                }
                break;
        }
    }

    private void UpdateTakeStock()
    {
        FaceDirection(shelfFacing);

        takeTimer -= Time.deltaTime;
        if (takeTimer <= 0f && shelf != null && !Held.IsFull)
        {
            takeTimer = takeInterval;

            if (ItemTransfer.TryMove(shelf.Stock, Held, shelf.AcceptedItem))
                stateTimer = 0f; // patience resets while stock keeps coming
        }

        stateTimer += Time.deltaTime;

        if (Held.IsFull)
        {
            GoToQueue();
        }
        else if (stateTimer >= patience)
        {
            if (Held.IsEmpty)
                LeaveStore(); // nothing to buy: leave without queueing
            else
                GoToQueue();
        }
    }

    private void GoToQueue()
    {
        path.Clear();
        foreach (Vector3 p in toQueuePath)
            path.Enqueue(p);
        path.Enqueue(queue.EntryPosition);
        // Joins the line on arrival at the entry, so a shopper still walking
        // back from a far display never holds up customers already waiting.
        SetState(CustomerState.WalkToQueue);
    }

    private void UpdateQueue()
    {
        if (path.Count > 0)
        {
            FollowPath();
            return;
        }

        if (queue.IndexOf(this) < 0)
            queue.Join(this);

        // Keep walking up to the current slot as the line advances.
        Vector3 slot = queue.SlotPosition(queue.IndexOf(this));
        if (MoveTowards(slot))
        {
            if (State != CustomerState.WaitInQueue)
                SetState(CustomerState.WaitInQueue);

            transform.rotation = Quaternion.RotateTowards(transform.rotation, queue.FacingRotation, turnSpeed * Time.deltaTime);
        }
        else if (State == CustomerState.WaitInQueue)
        {
            SetState(CustomerState.WalkToQueue); // moving up the line
        }
    }

    private void LeaveStore()
    {
        if (queue != null)
            queue.Leave(this);

        path.Clear();
        foreach (Vector3 point in exitPath)
            path.Enqueue(point);

        SetState(CustomerState.Exit);
    }

    // Returns true when the path is finished.
    private bool FollowPath()
    {
        while (path.Count > 0)
        {
            if (!MoveTowards(path.Peek()))
                return false;

            path.Dequeue();
        }

        return true;
    }

    // Returns true when at the target.
    private bool MoveTowards(Vector3 target)
    {
        target.y = transform.position.y;
        Vector3 offset = target - transform.position;

        if (offset.magnitude <= ArriveDistance)
        {
            transform.position = target;
            return true;
        }

        FaceDirection(offset);
        transform.position = Vector3.MoveTowards(transform.position, target, walkSpeed * Time.deltaTime);
        return (target - transform.position).magnitude <= ArriveDistance;
    }

    private void FaceDirection(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
            return;

        Quaternion look = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * Time.deltaTime);
    }

    private void SetState(CustomerState next)
    {
        State = next;
        stateTimer = 0f;
        takeTimer = 0f;
    }

    private void OnHeldChanged(ItemContainer container)
    {
        if (holdPoint == null)
            return;

        heldViews.Sync(container.Items, holdPoint, StackPosition);
    }

    private Vector3 StackPosition(int index)
    {
        float y = 0f;
        for (int i = 0; i < index; i++)
            y += Held.Items[i].StackHeight;
        return new Vector3(0f, y, 0f);
    }

    private void OnDestroy()
    {
        if (queue != null)
            queue.Leave(this);

        if (Held != null)
            Held.Changed -= OnHeldChanged;

        heldViews.Clear();
        Despawned?.Invoke(this);
    }
}
