using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Keeps one spawned visual GameObject per item in an <see cref="ItemContainer"/>.
/// Views are rebuilt from the container's contents, never the other way round,
/// so the visible count always equals the logical count.
///
/// Motion (visual only): when a view is removed by <see cref="Sync"/> its
/// world position is remembered for a moment; if the same kind of item
/// appears in another list right after (an <see cref="ItemTransfer"/> move:
/// plant → player → shelf → customer), the new view flies over from there
/// in a short arc. Otherwise new views pop in. Logic never waits for it.
/// </summary>
public class ItemViewList
{
    private struct Departure
    {
        public ItemDefinition Item;
        public Vector3 Position;
        public float Time;
    }

    // Shared by all lists: a move removes from one list and adds to another.
    private static readonly List<Departure> departures = new List<Departure>();
    private const float DepartureLifetime = 0.15f;

    // Domain Reload is disabled: clear the static list at every Play start.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => departures.Clear();

    private readonly List<GameObject> views = new List<GameObject>();
    private readonly List<ItemDefinition> viewItems = new List<ItemDefinition>();

    public int Count => views.Count;

    /// <summary>
    /// Makes the views match <paramref name="items"/>. Unchanged leading views
    /// are kept; everything from the first difference is respawned.
    /// </summary>
    public void Sync(
        IReadOnlyList<ItemDefinition> items,
        Transform parent,
        Func<int, Vector3> localPositionForIndex)
    {
        Sync(items, parent, localPositionForIndex, Quaternion.identity);
    }

    /// <summary>As <see cref="Sync(IReadOnlyList{ItemDefinition}, Transform, Func{int, Vector3})"/> with a local rotation for every view (e.g. corn cobs lying down).</summary>
    public void Sync(
        IReadOnlyList<ItemDefinition> items,
        Transform parent,
        Func<int, Vector3> localPositionForIndex,
        Quaternion localRotation)
    {
        int keep = 0;

        while (keep < views.Count && keep < items.Count &&
               views[keep] != null && viewItems[keep] == items[keep])
        {
            keep++;
        }

        for (int i = views.Count - 1; i >= keep; i--)
        {
            if (views[i] != null)
                departures.Add(new Departure { Item = viewItems[i], Position = views[i].transform.position, Time = UnityEngine.Time.time });
            DestroyView(views[i]);
            views.RemoveAt(i);
            viewItems.RemoveAt(i);
        }

        for (int i = keep; i < items.Count; i++)
        {
            ItemDefinition item = items[i];
            Vector3 local = localPositionForIndex(i);
            GameObject view = Spawn(item, parent, local, localRotation);
            if (view != null)
                ItemViewMotion.Begin(view, local, TakeDeparture(item));
            views.Add(view);
            viewItems.Add(item);
        }
    }

    // Most recent matching departure, if fresh. Removes it so it is used once.
    private static Vector3? TakeDeparture(ItemDefinition item)
    {
        float now = UnityEngine.Time.time;
        departures.RemoveAll(d => now - d.Time > DepartureLifetime);

        for (int i = departures.Count - 1; i >= 0; i--)
        {
            if (departures[i].Item == item)
            {
                Vector3 from = departures[i].Position;
                departures.RemoveAt(i);
                return from;
            }
        }
        return null;
    }

    /// <summary>Removes every view without any motion (owner destroyed, reset).</summary>
    public void Clear()
    {
        for (int i = 0; i < views.Count; i++)
            DestroyView(views[i]);

        views.Clear();
        viewItems.Clear();
    }

    private static GameObject Spawn(ItemDefinition item, Transform parent, Vector3 localPosition, Quaternion localRotation)
    {
        if (item == null || item.VisualPrefab == null || parent == null)
        {
            Debug.LogWarning("ItemViewList: missing item, visual prefab or parent; item shown as nothing.");
            return null;
        }

        GameObject view = UnityEngine.Object.Instantiate(item.VisualPrefab, parent);
        view.transform.localPosition = localPosition;
        view.transform.localRotation = localRotation;

        // Views are purely visual: they must not push the player or block zones.
        foreach (Collider col in view.GetComponentsInChildren<Collider>())
            col.enabled = false;

        return view;
    }

    private static void DestroyView(GameObject view)
    {
        if (view != null)
            UnityEngine.Object.Destroy(view);
    }
}
