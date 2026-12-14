using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public class TomatoGarden : MonoBehaviour
{
    [Header("Harvest Settings")]
    [SerializeField] private float harvestInterval = 0.4f;

    [Tooltip("Item added to the player's stack per harvest.")]
    [SerializeField] private ItemDefinition producedItem;

    // Counts each player once, however many of their colliders overlap.
    private readonly PlayerZoneOccupancy occupancy = new PlayerZoneOccupancy();

    private readonly Dictionary<PlayerCarryStack, float> timers =
        new Dictionary<PlayerCarryStack, float>();

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;

        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        // Occupancy relies on OnTriggerStay every physics step; a sleeping
        // body could stop those callbacks.
        rb.sleepThreshold = 0f;

        if (producedItem == null)
            Debug.LogWarning("TomatoGarden has no producedItem assigned; it will not harvest.", this);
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

            if (player.IsFull)
                continue;

            float timer = timers[player] + Time.deltaTime;

            if (timer >= harvestInterval)
            {
                Harvest(player);
                timer -= harvestInterval;

                // No catch-up bursts after a frame hitch.
                if (timer >= harvestInterval)
                    timer = 0f;
            }

            timers[player] = timer;
        }
    }

    // Placeholder unlimited source until the Phase 2 crop lifecycle.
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

    private void OnPlayerEntered(PlayerCarryStack entered)
    {
        if (entered != null)
            timers[entered] = 0f;
    }

    private void OnPlayerPruned(PlayerCarryStack player)
    {
        timers.Remove(player);
    }
}
