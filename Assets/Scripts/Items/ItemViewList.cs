using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Keeps one spawned visual GameObject per item in an <see cref="ItemContainer"/>.
/// Views are rebuilt from the container's contents, never the other way round,
/// so the visible count always equals the logical count.
/// </summary>
public class ItemViewList
{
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
        int keep = 0;

        while (keep < views.Count && keep < items.Count &&
               views[keep] != null && viewItems[keep] == items[keep])
        {
            keep++;
        }

        for (int i = views.Count - 1; i >= keep; i--)
        {
            DestroyView(views[i]);
            views.RemoveAt(i);
            viewItems.RemoveAt(i);
        }

        for (int i = keep; i < items.Count; i++)
        {
            ItemDefinition item = items[i];
            GameObject view = Spawn(item, parent, localPositionForIndex(i));
            views.Add(view);
            viewItems.Add(item);
        }
    }

    public void Clear()
    {
        for (int i = 0; i < views.Count; i++)
            DestroyView(views[i]);

        views.Clear();
        viewItems.Clear();
    }

    private static GameObject Spawn(ItemDefinition item, Transform parent, Vector3 localPosition)
    {
        if (item == null || item.VisualPrefab == null || parent == null)
        {
            Debug.LogWarning("ItemViewList: missing item, visual prefab or parent; item shown as nothing.");
            return null;
        }

        GameObject view = UnityEngine.Object.Instantiate(item.VisualPrefab, parent);
        view.transform.localPosition = localPosition;
        view.transform.localRotation = Quaternion.identity;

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
