using UnityEngine;

/// <summary>
/// Placeholder visuals for a <see cref="CropPlot"/>, built from primitives
/// (TEMPORARY ART — replace with modelled stages later):
///   Empty: bare soil (nothing shown)
///   Planted: small seedling
///   Growing / Regenerating: plant grows with progress; unripe fruit after ripeningFraction
///   Ready: full plant + one real ripe item view per ReadyStock item, gently pulsing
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
    private Transform[] unripeFruit;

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
        bool showPlant = state == CropState.Growing || state == CropState.Regenerating || state == CropState.Ready;
        bool showUnripe = (state == CropState.Growing || state == CropState.Regenerating) &&
                          progress >= plot.Crop.RipeningFraction;

        seedling.gameObject.SetActive(showSeedling);
        stalk.gameObject.SetActive(showPlant);
        foliage.gameObject.SetActive(showPlant);
        unripeRoot.gameObject.SetActive(showUnripe);
        ripeRoot.gameObject.SetActive(state == CropState.Ready);

        if (showSeedling)
        {
            float t = Mathf.Clamp01(progress / Mathf.Max(0.01f, plot.Crop.SeedlingFraction));
            seedling.localScale = Vector3.one * Mathf.Lerp(0.08f, 0.2f, t);
        }

        if (showPlant)
        {
            float size = state == CropState.Ready ? 1f : Mathf.Lerp(0.35f, 1f, progress);
            float height = fullPlantHeight * size;

            stalk.localScale = new Vector3(0.08f, height * 0.5f, 0.08f);
            stalk.localPosition = new Vector3(0f, height * 0.5f, 0f);

            foliage.localScale = Vector3.one * foliageDiameter * size;
            foliage.localPosition = new Vector3(0f, height * 0.75f, 0f);
        }

        if (state == CropState.Ready)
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
        int count = Mathf.Max(1, plot.Crop.YieldPerCycle);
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

        int count = Mathf.Max(1, plot.Crop.YieldPerCycle);
        unripeFruit = new Transform[count];

        for (int i = 0; i < count; i++)
        {
            unripeFruit[i] = MakePrimitive(PrimitiveType.Sphere, "Unripe" + i, unripeRoot, unripeFruitMaterial);
            unripeFruit[i].localPosition = FruitPosition(i);
            unripeFruit[i].localScale = Vector3.one * unripeFruitScale;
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
