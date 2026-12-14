using UnityEngine;

/// <summary>
/// Harvest station. Timing comes from the <see cref="ProximityZone"/> on
/// the same GameObject (Continuous; e.g. delay 0.4 s, interval 0.4 s): each
/// tick adds one item to the player's stack via <see cref="ItemTransfer"/>.
/// Placeholder unlimited source until the Phase 2 crop lifecycle.
/// </summary>
[RequireComponent(typeof(ProximityZone))]
public class TomatoGarden : MonoBehaviour
{
    [Tooltip("Item added to the player's stack per harvest.")]
    [SerializeField] private ItemDefinition producedItem;

    private ProximityZone zone;

    private void Awake()
    {
        zone = GetComponent<ProximityZone>();

        if (producedItem == null)
            Debug.LogWarning("TomatoGarden has no producedItem assigned; it will not harvest.", this);
    }

    private void OnEnable()
    {
        if (zone == null)
            zone = GetComponent<ProximityZone>();

        zone.Ticked += Harvest;
        zone.TickCondition = CanHarvest;
    }

    private void OnDisable()
    {
        zone.Ticked -= Harvest;

        if (zone.TickCondition == (System.Func<PlayerCarryStack, bool>)CanHarvest)
            zone.TickCondition = null;
    }

    private bool CanHarvest(PlayerCarryStack player)
    {
        return producedItem != null && player.Carried.CanAccept(producedItem);
    }

    private void Harvest(PlayerCarryStack player)
    {
        if (ItemTransfer.TryProduce(player.Carried, producedItem))
        {
            Debug.Log(
                "Collected " + producedItem.DisplayName.ToLowerInvariant() + "! Carrying: " +
                player.CurrentAmount + "/" + player.CarryCapacity
            );
        }
    }
}
