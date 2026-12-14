using UnityEngine;

/// <summary>
/// Placeholder visuals for a <see cref="CropPlot"/>, built from primitives
/// (TEMPORARY ART — replace with modelled stages later):
///   Empty: bare soil (nothing shown)
///   Planted: small seedling
///   Growing: plant grows with progress; unripe fruit after ripeningFraction
///   Producing (Ready / Regenerating): full plant, one real ripe item view per
///   ReadyStock item (gently pulsing) plus one green fruit per regrowing slot
///   that swells as it regrows
///
/// Ripe fruit views come from <see cref="ItemViewList"/>, so the number of
/// fruit on the plant always equals the plot's ready quantity.
/// Place on a unit-scaled transform at the soil surface.
/// </summary>
public class CropPlotView : MonoBehaviour
{
    [Header("Materials")]
    [SerializeField] private Material plantMaterial;
    [SerializeField] private Material unripeFruitMaterial;

    [Header("Shape")]
    [SerializeField] private float fullPlantHeight = 0.9f;
    [SerializeField] private float foliageDiameter = 0.7f;
    [SerializeField] private float fruitRingRadius = 0.32f;
    [SerializeField] private float unripeFruitScale = 0.18f;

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
    private readonly System.Collections.Generic.List<Transform> unripeFruit =
        new System.Collections.Generic.List<Transform>();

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

        bool showSeedling = state == CropState.Planted;
        bool showPlant = state == CropState.Growing || plot.IsProducing;

        seedling.gameObject.SetActive(showSeedling);
        stalk.gameObject.SetActive(showPlant);
        foliage.gameObject.SetActive(showPlant);
        ripeRoot.gameObject.SetActive(plot.ReadyQuantity > 0);
        UpdateUnripe(state, progress);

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

        if (plot.ReadyQuantity > 0)
        {
            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            ripeRoot.localScale = Vector3.one * pulse;
        }
    }

    private void OnPlotChanged(CropPlot changed)
    {
        ripeViews.Sync(changed.ReadyStock.Items, ripeRoot, FruitPosition);
    }

    // Fruit sits in a ring around the plant at varied heights.
    private Vector3 FruitPosition(int index)
    {
        int count = Mathf.Max(1, plot.YieldPerCycle);
        float angle = index * Mathf.PI * 2f / count;
        float y = fullPlantHeight * (0.45f + 0.2f * ((index % 3) / 2f));
        return new Vector3(Mathf.Cos(angle) * fruitRingRadius, y, Mathf.Sin(angle) * fruitRingRadius);
    }

    private void EnsureBuilt()
    {
        if (seedling != null)
            return;

        seedling = MakePrimitive(PrimitiveType.Sphere, "Seedling", transform, plantMaterial);
        stalk = MakePrimitive(PrimitiveType.Cylinder, "Stalk", transform, plantMaterial);
        foliage = MakePrimitive(PrimitiveType.Sphere, "Foliage", transform, plantMaterial);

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

        for (int i = 0; i < unripeFruit.Count; i++)
        {
            bool visible = i < show;
            unripeFruit[i].gameObject.SetActive(visible);
            if (!visible)
                continue;

            float grow = plot.IsProducing ? plot.RegrowFraction(i) : 1f;
            unripeFruit[i].localPosition = FruitPosition(firstSlot + i);
            unripeFruit[i].localScale = Vector3.one * unripeFruitScale * Mathf.Lerp(0.3f, 1f, grow);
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
