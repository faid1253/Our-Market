using UnityEngine;

/// <summary>
/// The single boundary through which items enter, move between and leave
/// containers (garden → player → shelf → customer).
///
/// - <see cref="TryMove"/> is atomic: it checks both sides first, then removes
///   one item and adds exactly one item. The total item count is unchanged.
/// - <see cref="TryProduce"/> is the only way items are created (harvest).
/// - <see cref="TryConsume"/> is the only way items are destroyed (sale, spoil).
///
/// Visual timing never affects these calls; views react afterwards.
/// </summary>
public static class ItemTransfer
{
    /// <summary>Moves one <paramref name="item"/> from source to destination.</summary>
    public static bool TryMove(ItemContainer from, ItemContainer to, ItemDefinition item)
    {
        if (from == null || to == null || item == null || from == to)
            return false;

        if (from.CountOf(item) == 0 || !to.CanAccept(item))
            return false;

        int totalBefore = from.Count + to.Count;

        if (!from.RemoveLastInternal(item))
            return false;

        to.AddInternal(item);

        Debug.Assert(
            from.Count + to.Count == totalBefore,
            $"ItemTransfer: item count changed moving {item.name} from {from.Label} to {to.Label}"
        );

        return true;
    }

    /// <summary>Moves the top item of <paramref name="from"/>, whatever it is, if accepted.</summary>
    public static bool TryMoveTop(ItemContainer from, ItemContainer to)
    {
        return from != null && TryMove(from, to, from.Top);
    }

    /// <summary>Creates one new item in <paramref name="to"/> (e.g. harvesting).</summary>
    public static bool TryProduce(ItemContainer to, ItemDefinition item)
    {
        if (to == null || item == null || !to.CanAccept(item))
            return false;

        to.AddInternal(item);
        return true;
    }

    /// <summary>Destroys one <paramref name="item"/> held by <paramref name="from"/> (e.g. sold).</summary>
    public static bool TryConsume(ItemContainer from, ItemDefinition item)
    {
        return from != null && item != null && from.RemoveLastInternal(item);
    }
}
