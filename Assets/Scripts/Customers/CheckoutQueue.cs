using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ordered line of customers in front of the counter. Slot 0 is the
/// customer being (or next to be) served; slot i stands at
/// firstSlot + i * slotSpacing. Customers walk to their slot and move up
/// as the line advances.
/// </summary>
public class CheckoutQueue : MonoBehaviour
{
    [Tooltip("Where the front customer stands (facing the counter).")]
    [SerializeField] private Transform firstSlot;

    [Tooltip("World offset from one slot to the next (away from the counter).")]
    [SerializeField] private Vector3 slotSpacing = new Vector3(0f, 0f, -1.1f);

    [Tooltip("Customers walk here first, then up the line to their slot.")]
    [SerializeField] private Transform entryPoint;

    private readonly List<CustomerController> line = new List<CustomerController>();

    public int Count => line.Count;
    public CustomerController Head => line.Count > 0 ? line[0] : null;
    public Vector3 EntryPosition => entryPoint != null ? entryPoint.position : SlotPosition(line.Count);
    public Quaternion FacingRotation => firstSlot != null ? firstSlot.rotation : Quaternion.identity;

    public int Join(CustomerController customer)
    {
        if (customer == null)
            return -1;

        if (!line.Contains(customer))
            line.Add(customer);

        return line.IndexOf(customer);
    }

    public void Leave(CustomerController customer)
    {
        line.Remove(customer);
    }

    public int IndexOf(CustomerController customer) => line.IndexOf(customer);

    public Vector3 SlotPosition(int index)
    {
        Vector3 origin = firstSlot != null ? firstSlot.position : transform.position;
        return origin + slotSpacing * Mathf.Max(0, index);
    }

    private void OnDisable()
    {
        line.Clear();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        for (int i = 0; i < 4; i++)
            Gizmos.DrawWireSphere(SlotPosition(i) + Vector3.up * 0.5f, 0.35f);
    }
}
