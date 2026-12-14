using UnityEngine;

public enum ItemCategory
{
    Produce,
    AnimalProduct,
    Ingredient,
    PreparedGood
}

/// <summary>
/// Static description of one kind of item (tomato first). Containers hold
/// references to these; GameObjects in the world are only views of them.
/// </summary>
[CreateAssetMenu(fileName = "NewItem", menuName = "Our Market/Item Definition")]
public class ItemDefinition : ScriptableObject
{
    [Tooltip("Stable ID used by saves and networking. Never change after release.")]
    [SerializeField] private string itemId = "";

    [SerializeField] private string displayName = "";

    [SerializeField] private ItemCategory category = ItemCategory.Produce;

    [Header("Visuals")]
    [Tooltip("Prefab spawned as the visible view of one item. Its colliders are disabled while displayed.")]
    [SerializeField] private GameObject visualPrefab;

    [Tooltip("Vertical space one item takes in the player's carried stack (m).")]
    [Min(0f)]
    [SerializeField] private float stackHeight = 0.35f;

    [Header("Economy")]
    [Tooltip("Sale price per item, in whole currency units.")]
    [Min(0)]
    [SerializeField] private int saleValue = 5;

    public string ItemId => itemId;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public ItemCategory Category => category;
    public GameObject VisualPrefab => visualPrefab;
    public float StackHeight => stackHeight;
    public int SaleValue => saleValue;

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(itemId))
            Debug.LogWarning($"ItemDefinition '{name}' has no itemId.", this);
    }
}
