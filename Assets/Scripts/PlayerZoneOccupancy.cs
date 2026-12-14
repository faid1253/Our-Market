using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks which players are inside a trigger zone, counting each player
/// once no matter how many of their colliders overlap the zone
/// (e.g. a CharacterController plus a CapsuleCollider).
///
/// Zones forward OnTriggerEnter / OnTriggerStay / OnTriggerExit here and
/// run their timers once per player from Update, instead of once per
/// collider from OnTriggerStay.
///
/// Orphan safety: Unity sends no OnTriggerExit for a collider that is
/// disabled, deactivated or destroyed while inside, and a teleport that
/// disables/re-enables a CharacterController loses its exit too. Every
/// tracked collider must therefore keep reporting OnTriggerStay; one that
/// goes silent for more than one physics step is dropped by PruneInvalid.
/// </summary>
public class PlayerZoneOccupancy
{
    // A collider is stale if it missed more than this many physics steps.
    private const float StaleAfterFixedSteps = 1.5f;

    private struct Entry
    {
        public PlayerCarryStack Player;
        public float LastSeen; // Time.fixedTime of last enter/stay
    }

    // Keyed by collider so exits still resolve after hierarchy changes.
    private readonly Dictionary<Collider, Entry> colliders =
        new Dictionary<Collider, Entry>();

    // Number of overlapping colliders per player.
    private readonly Dictionary<PlayerCarryStack, int> colliderCounts =
        new Dictionary<PlayerCarryStack, int>();

    // Stable list for iteration (avoids modifying a dictionary while
    // enumerating it).
    private readonly List<PlayerCarryStack> players =
        new List<PlayerCarryStack>();

    private readonly List<Collider> pruneBuffer = new List<Collider>();

    /// <summary>Players currently inside, each listed exactly once.</summary>
    public IReadOnlyList<PlayerCarryStack> Players => players;

    public int PlayerCount => players.Count;

    public int ColliderCount => colliders.Count;

    public bool Contains(PlayerCarryStack player) =>
        player != null && colliderCounts.ContainsKey(player);

    /// <summary>
    /// Call from OnTriggerEnter. Returns the player if this is that player's
    /// first collider in the zone (a genuine new entry), else null.
    /// </summary>
    public PlayerCarryStack AddCollider(Collider other, float fixedTime)
    {
        if (other == null)
            return null;

        if (colliders.TryGetValue(other, out Entry existing))
        {
            existing.LastSeen = fixedTime;
            colliders[other] = existing;
            return null;
        }

        PlayerCarryStack player = other.GetComponentInParent<PlayerCarryStack>();

        if (player == null)
            return null;

        colliders.Add(other, new Entry { Player = player, LastSeen = fixedTime });

        if (colliderCounts.TryGetValue(player, out int count))
        {
            colliderCounts[player] = count + 1;
            return null;
        }

        colliderCounts.Add(player, 1);
        players.Add(player);
        return player;
    }

    /// <summary>
    /// Call from OnTriggerStay. Refreshes a tracked collider; also registers
    /// one whose OnTriggerEnter was missed. Returns the player on a genuine
    /// new entry, else null.
    /// </summary>
    public PlayerCarryStack MarkSeen(Collider other, float fixedTime)
    {
        return AddCollider(other, fixedTime);
    }

    /// <summary>
    /// Call from OnTriggerExit. Returns the player if that was the player's
    /// last collider in the zone (a genuine exit), else null.
    /// </summary>
    public PlayerCarryStack RemoveCollider(Collider other)
    {
        if (other == null || !colliders.TryGetValue(other, out Entry entry))
            return null;

        colliders.Remove(other);
        return DecrementPlayer(entry.Player) ? entry.Player : null;
    }

    /// <summary>
    /// Call once per frame. Drops colliders that were destroyed, disabled,
    /// deactivated or stopped reporting OnTriggerStay, and players that were
    /// destroyed. Calls onPlayerExited for each player no longer present.
    /// </summary>
    public void PruneInvalid(
        float fixedTime,
        float fixedDeltaTime,
        System.Action<PlayerCarryStack> onPlayerExited)
    {
        if (colliders.Count == 0)
            return;

        float staleBefore = fixedTime - fixedDeltaTime * StaleAfterFixedSteps;

        pruneBuffer.Clear();

        foreach (KeyValuePair<Collider, Entry> pair in colliders)
        {
            Collider col = pair.Key;

            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy ||
                pair.Value.Player == null || pair.Value.LastSeen < staleBefore)
            {
                pruneBuffer.Add(col);
            }
        }

        for (int i = 0; i < pruneBuffer.Count; i++)
        {
            // Lookups still work for destroyed Unity objects: the key is the
            // same managed reference even though it compares == null.
            Collider col = pruneBuffer[i];
            PlayerCarryStack player = colliders[col].Player;
            colliders.Remove(col);

            if (DecrementPlayer(player))
                onPlayerExited?.Invoke(player);
        }

        pruneBuffer.Clear();
    }

    /// <summary>Forgets everyone (zone disabled or destroyed).</summary>
    public void Clear()
    {
        colliders.Clear();
        colliderCounts.Clear();
        players.Clear();
    }

    private bool DecrementPlayer(PlayerCarryStack player)
    {
        if (!colliderCounts.TryGetValue(player, out int count))
            return false;

        if (count > 1)
        {
            colliderCounts[player] = count - 1;
            return false;
        }

        colliderCounts.Remove(player);
        players.Remove(player);
        return true;
    }
}
