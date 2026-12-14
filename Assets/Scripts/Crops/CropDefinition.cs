using UnityEngine;

/// <summary>
/// Data for one crop type. Adding a new crop (e.g. lettuce) is a new asset
/// of this type plus its ItemDefinition; no code changes.
/// </summary>
[CreateAssetMenu(fileName = "NewCrop", menuName = "Our Market/Crop Definition")]
public class CropDefinition : ScriptableObject
{
    [Tooltip("Stable ID used by saves. Never change after release.")]
    [SerializeField] private string cropId = "";

    [Tooltip("Item each ripe fruit becomes when harvested.")]
    [SerializeField] private ItemDefinition producedItem;

    [Header("Timing (seconds)")]
    [Tooltip("Standing on empty soil this long plants the crop.")]
    [Min(0f)] [SerializeField] private float plantDwell = 0.4f;

    [Tooltip("Planted → ready.")]
    [Min(0.1f)] [SerializeField] private float growthTime = 15f;

    [Tooltip("Harvested-out → ready again (only if the crop regrows).")]
    [Min(0.1f)] [SerializeField] private float regrowTime = 15f;

    [Tooltip("Standing near ready produce this long before collecting starts.")]
    [Min(0f)] [SerializeField] private float harvestDwell = 0.25f;

    [Tooltip("Seconds between collected items while harvesting.")]
    [Min(0.02f)] [SerializeField] private float harvestInterval = 0.2f;

    [Header("Yield")]
    [Tooltip("Real items produced per growth cycle.")]
    [Min(1)] [SerializeField] private int yieldPerCycle = 6;

    [Tooltip("True: regrows after being harvested out. False: back to empty soil (replant).")]
    [SerializeField] private bool regrows = true;

    [Header("Visual stages (fraction of growth)")]
    [Tooltip("Below this the plant shows as a seedling (state Planted).")]
    [Range(0.05f, 0.9f)] [SerializeField] private float seedlingFraction = 0.25f;

    [Tooltip("From this point unripe fruit appears.")]
    [Range(0.1f, 0.99f)] [SerializeField] private float ripeningFraction = 0.7f;

    public string CropId => cropId;
    public ItemDefinition ProducedItem => producedItem;
    public float PlantDwell => plantDwell;
    public float GrowthTime => growthTime;
    public float RegrowTime => regrowTime;
    public float HarvestDwell => harvestDwell;
    public float HarvestInterval => harvestInterval;
    public int YieldPerCycle => yieldPerCycle;
    public bool Regrows => regrows;
    public float SeedlingFraction => seedlingFraction;
    public float RipeningFraction => Mathf.Max(ripeningFraction, seedlingFraction);

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(cropId))
            Debug.LogWarning($"CropDefinition '{name}' has no cropId.", this);

        if (producedItem == null)
            Debug.LogWarning($"CropDefinition '{name}' has no producedItem.", this);
    }
}
