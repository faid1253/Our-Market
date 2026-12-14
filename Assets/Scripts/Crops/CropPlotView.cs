using System.Collections.Generic;
using UnityEngine;

public enum CropLook
{
    /// <summary>One leafy bush with fruit around it (tomato; the original look).</summary>
    Bush,
    /// <summary>One tall stalk per fruit slot, a cob on its side (corn).</summary>
    Stalks,
    /// <summary>One clump of thin stalks per slot, green then golden, bundle on top (wheat).</summary>
    Grain
}

/// <summary>
/// Placeholder visuals for a <see cref="CropPlot"/>, built from primitives
/// (TEMPORARY ART — replace with modelled stages later):
///   Empty: bare soil (nothing shown)
///   Planted: small seedling(s)
///   Growing: plant(s) grow with progress; unripe fruit after ripeningFraction
///   Producing (Ready / Regenerating): full plant(s), one real ripe item view
///   per ReadyStock item plus one green fruit per regrowing slot that swells
///   as it regrows
///
/// Ripe fruit views come from <see cref="ItemViewList"/>, so the number of
/// fruit on the plant always equals the plot's ready quantity.
/// Place on a unit-scaled transform at the soil surface.
/// </summary>
public class CropPlotView : MonoBehaviour
{
    [SerializeField] private CropLook look = CropLook.Bush;

    [Header("Materials")]
    [SerializeField] private Material plantMaterial;
    [SerializeField] private Material unripeFruitMaterial;
    [Tooltip("Grain: stalk colour once ripe (golden). Stalks: tassel colour. Optional.")]
    [SerializeField] private Material matureMaterial;

    [Header("Shape")]
    [SerializeField] private float fullPlantHeight = 0.9f;
    [SerializeField] private float foliageDiameter = 0.7f;
    [SerializeField] private float fruitRingRadius = 0.32f;
    [SerializeField] private float unripeFruitScale = 0.18f;
    [Tooltip("Stalks / Grain: distance between plants in the 2-column grid.")]
    [SerializeField] private float slotSpacing = 0.8f;

    [Header("Ready feedback")]
    [SerializeField] private float pulseAmount = 0.06f;
    [SerializeField] private float pulseSpeed = 5f;

    private CropPlot plot;
    private readonly ItemViewList ripeViews = new ItemViewList();

    private Transform seedling;
    private Transform stalk;
    private Transform foliage;
    private Transform unripeRoot;
    private Transform ripeRoot;
    private Transform plantsRoot;
    private readonly List<Transform> unripeFruit = new List<Transform>();
    private readonly List<Transform> plants = new List<Transform>();
    private readonly List<Renderer> plantRenderers = new List<Renderer>();
    private bool showingMature;

    public CropLook Look => look;

    public void Bind(CropPlot cropPlot)
    {
        if (plot != null)
            plot.Changed -= OnPlotChanged;

        plot = cropPlot;
        EnsureBuilt();
        plot.Changed += OnPlotChanged;
        OnPlotChanged(plot);
    }

    private void OnDestroy()
    {
        if (plot != null)
            plot.Changed -= OnPlotChanged;

        ripeViews.Clear();
    }

    private void Update()
    {
        if (plot == null)
            return;

        float progress = plot.GrowthProgress;
        CropState state = plot.State;

        if (look == CropLook.Bush)
            UpdateBush(state, progress);
        else
            UpdateSlotPlants(state, progress);

        ripeRoot.gameObject.SetActive(plot.ReadyQuantity > 0);
        UpdateUnripe(state, progress);

        if (plot.ReadyQuantity > 0)
        {
            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            ripeRoot.localScale = Vector3.one * pulse;
        }
    }

    private void UpdateBush(CropState state, float progress)
    {
        bool showSeedling = state == CropState.Planted;
        bool showPlant = state == CropState.Growing || plot.IsProducing;

        seedling.gameObject.SetActive(showSeedling);
        stalk.gameObject.SetActive(showPlant);
        foliage.gameObject.SetActive(showPlant);

        if (showSeedling)
        {
            float t = Mathf.Clamp01(progress / Mathf.Max(0.01f, plot.Crop.SeedlingFraction));
            seedling.localScale = Vector3.one * Mathf.Lerp(0.08f, 0.2f, t);
        }

        if (showPlant)
        {
            float size = plot.IsProducing ? 1f : Mathf.Lerp(0.35f, 1f, progress);
            float height = fullPlantHeight * size;

            stalk.localScale = new Vector3(0.08f, height * 0.5f, 0.08f);
            stalk.localPosition = new Vector3(0f, height * 0.5f, 0f);

            foliage.localScale = Vector3.one * foliageDiameter * size;
            foliage.localPosition = new Vector3(0f, height * 0.75f, 0f);
        }
    }

    // Corn / wheat: one plant per fruit slot, scaled with growth.
    private void UpdateSlotPlants(CropState state, float progress)
    {
        int slots = Mathf.Max(1, plot.YieldPerCycle);
        while (plants.Count < slots)
            plants.Add(BuildSlotPlant(plants.Count));

        bool visible = state != CropState.Empty;
        float size = plot.IsProducing ? 1f :
            state == CropState.Planted ? Mathf.Lerp(0.12f, 0.3f, Mathf.Clamp01(progress / Mathf.Max(0.01f, plot.Crop.SeedlingFraction))) :
            Mathf.Lerp(0.3f, 1f, progress);

        for (int i = 0; i < plants.Count; i++)
        {
            bool on = visible && i < slots;
            if (plants[i].gameObject.activeSelf != on) plants[i].gameObject.SetActive(on);
            if (!on) continue;
            plants[i].localPosition = SlotBase(i);
            float sway = Mathf.Sin(Time.time * 1.6f + i) * 2f;
            plants[i].localRotation = Quaternion.Euler(sway, 0f, sway * 0.5f);
            plants[i].localScale = new Vector3(Mathf.Lerp(0.6f, 1f, size), size, Mathf.Lerp(0.6f, 1f, size));
        }

        // Wheat turns golden once ripe.
        bool mature = look == CropLook.Grain && plot.IsProducing && matureMaterial != null;
        if (mature != showingMature)
        {
            showingMature = mature;
            foreach (Renderer r in plantRenderers)
                if (r != null) r.sharedMaterial = mature ? matureMaterial : plantMaterial;
        }
    }

    private Transform BuildSlotPlant(int index)
    {
        Transform root = new GameObject("Plant" + index).transform;
        root.SetParent(plantsRoot, false);
        List<Renderer> made = new List<Renderer>();

        if (look == CropLook.Stalks)
        {
            // Tall corn stalk with two long leaves and a tassel.
            Transform s = MakePrimitive(PrimitiveType.Cylinder, "Stalk", root, plantMaterial);
            s.localScale = new Vector3(0.09f, fullPlantHeight * 0.5f, 0.09f);
            s.localPosition = new Vector3(0f, fullPlantHeight * 0.5f, 0f);
            made.Add(s.GetComponent<Renderer>());

            for (int k = 0; k < 2; k++)
            {
                Transform leaf = MakePrimitive(PrimitiveType.Cube, "Leaf" + k, root, plantMaterial);
                leaf.localScale = new Vector3(0.5f, 0.03f, 0.12f);
                leaf.localPosition = new Vector3(k == 0 ? 0.22f : -0.22f, fullPlantHeight * (0.45f + 0.2f * k), 0f);
                leaf.localRotation = Quaternion.Euler(0f, 0f, k == 0 ? 25f : -25f);
                made.Add(leaf.GetComponent<Renderer>());
            }

            Transform tassel = MakePrimitive(PrimitiveType.Sphere, "Tassel", root, matureMaterial != null ? matureMaterial : plantMaterial);
            tassel.localScale = new Vector3(0.12f, 0.2f, 0.12f);
            tassel.localPosition = new Vector3(0f, fullPlantHeight * 1.03f, 0f);
        }
        else
        {
            // Wheat clump: a centre stalk and four around it, each with a head.
            for (int k = 0; k < 5; k++)
            {
                float a = k * Mathf.PI * 2f / 4f;
                Vector3 off = k == 0 ? Vector3.zero : new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.12f;
                Transform s = MakePrimitive(PrimitiveType.Cylinder, "Stalk" + k, root, plantMaterial);
                s.localScale = new Vector3(0.035f, fullPlantHeight * 0.5f, 0.035f);
                s.localPosition = off + new Vector3(0f, fullPlantHeight * 0.5f, 0f);
                s.localRotation = Quaternion.Euler(off.z * 60f, 0f, -off.x * 60f);
                made.Add(s.GetComponent<Renderer>());

                Transform h = MakePrimitive(PrimitiveType.Sphere, "Head" + k, root, plantMaterial);
                h.localScale = new Vector3(0.07f, 0.16f, 0.07f);
                h.localPosition = off * 1.6f + new Vector3(0f, fullPlantHeight * 1.0f, 0f);
                made.Add(h.GetComponent<Renderer>());
            }
        }

        plantRenderers.AddRange(made);
        if (showingMature && matureMaterial != null)
            foreach (Renderer r in made) r.sharedMaterial = matureMaterial;

        return root;
    }

    private void OnPlotChanged(CropPlot changed)
    {
        ripeViews.Sync(changed.ReadyStock.Items, ripeRoot, FruitPosition, FruitRotation());
    }

    private Quaternion FruitRotation() =>
        look == CropLook.Stalks ? Quaternion.Euler(0f, 0f, 20f) : Quaternion.identity;

    // Grid base of slot i (Stalks / Grain): two columns, centred.
    private Vector3 SlotBase(int index)
    {
        int slots = Mathf.Max(1, plot != null ? plot.YieldPerCycle : 1);
        int rows = Mathf.CeilToInt(slots / 2f);
        int col = index % 2;
        int row = index / 2;
        return new Vector3((col - 0.5f) * slotSpacing, 0f, (row - (rows - 1) / 2f) * slotSpacing);
    }

    private Vector3 FruitPosition(int index)
    {
        switch (look)
        {
            case CropLook.Stalks:
                // Cob on the side of its stalk.
                return SlotBase(index) + new Vector3(0.12f, fullPlantHeight * 0.62f, 0f);
            case CropLook.Grain:
                // Bundle resting at the top of its clump.
                return SlotBase(index) + new Vector3(0f, fullPlantHeight * 0.75f, 0f);
            default:
            {
                // Fruit sits in a ring around the plant at varied heights.
                int count = Mathf.Max(1, plot.YieldPerCycle);
                float angle = index * Mathf.PI * 2f / count;
                float y = fullPlantHeight * (0.45f + 0.2f * ((index % 3) / 2f));
                return new Vector3(Mathf.Cos(angle) * fruitRingRadius, y, Mathf.Sin(angle) * fruitRingRadius);
            }
        }
    }

    private void EnsureBuilt()
    {
        if (unripeRoot != null)
            return;

        if (look == CropLook.Bush)
        {
            seedling = MakePrimitive(PrimitiveType.Sphere, "Seedling", transform, plantMaterial);
            stalk = MakePrimitive(PrimitiveType.Cylinder, "Stalk", transform, plantMaterial);
            foliage = MakePrimitive(PrimitiveType.Sphere, "Foliage", transform, plantMaterial);
        }
        else
        {
            plantsRoot = new GameObject("Plants").transform;
            plantsRoot.SetParent(transform, false);
        }

        unripeRoot = new GameObject("UnripeFruit").transform;
        unripeRoot.SetParent(transform, false);

        ripeRoot = new GameObject("RipeFruit").transform;
        ripeRoot.SetParent(transform, false);
    }

    // Green fruit: during first growth one per slot (after ripeningFraction);
    // while producing one per regrowing slot, placed after the ripe ones and
    // swelling with its own regrow progress.
    private void UpdateUnripe(CropState state, float progress)
    {
        int show = 0;
        if (state == CropState.Growing && progress >= plot.Crop.RipeningFraction)
            show = plot.YieldPerCycle;
        else if (plot.IsProducing)
            show = plot.RegrowingCount;

        while (unripeFruit.Count < show)
            unripeFruit.Add(MakePrimitive(PrimitiveType.Sphere, "Unripe" + unripeFruit.Count, unripeRoot, unripeFruitMaterial));

        int firstSlot = plot.IsProducing ? plot.ReadyQuantity : 0;
        Vector3 shape = look == CropLook.Bush ? Vector3.one
            : look == CropLook.Stalks ? new Vector3(0.6f, 1.6f, 0.6f)
            : new Vector3(1.4f, 0.7f, 0.7f);

        for (int i = 0; i < unripeFruit.Count; i++)
        {
            bool visible = i < show;
            unripeFruit[i].gameObject.SetActive(visible);
            if (!visible)
                continue;

            float grow = plot.IsProducing ? plot.RegrowFraction(i) : 1f;
            unripeFruit[i].localPosition = FruitPosition(firstSlot + i);
            unripeFruit[i].localScale = Vector3.Scale(shape, Vector3.one * unripeFruitScale * Mathf.Lerp(0.3f, 1f, grow));
        }
    }

    private static Transform MakePrimitive(PrimitiveType type, string name, Transform parent, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;

        // Visual only: no physics.
        Object.Destroy(go.GetComponent<Collider>());

        if (material != null)
            go.GetComponent<Renderer>().sharedMaterial = material;

        go.transform.SetParent(parent, false);
        return go.transform;
    }
}
