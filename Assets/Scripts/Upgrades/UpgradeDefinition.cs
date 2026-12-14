using UnityEngine;

public enum UpgradeKind
{
    CarryCapacity, // +N items the player can carry
    MoveSpeed,     // +N m/s player speed
    GardenYield    // +N tomatoes per harvest cycle on one garden bed
}

/// <summary>
/// Data for one upgrade track: what it changes, by how much per level, and
/// the price of each level. A new upgrade is a new asset.
/// </summary>
[CreateAssetMenu(fileName = "NewUpgrade", menuName = "Our Market/Upgrade Definition")]
public class UpgradeDefinition : ScriptableObject
{
    [Tooltip("Stable ID for saves. Never change after release.")]
    [SerializeField] private string upgradeId = "";
    [SerializeField] private string displayName = "";
    [SerializeField] private UpgradeKind kind;

    [Tooltip("Added per level (rounded for whole-number kinds).")]
    [SerializeField] private float amountPerLevel = 1f;

    [Tooltip("Price of each level in order; the count is the number of levels.")]
    [SerializeField] private int[] levelCosts = { 30, 80, 200 };

    public string UpgradeId => upgradeId;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public UpgradeKind Kind => kind;
    public float AmountPerLevel => amountPerLevel;
    public int LevelCount => levelCosts != null ? levelCosts.Length : 0;

    public int CostOfLevel(int levelIndex)
    {
        if (levelCosts == null || levelIndex < 0 || levelIndex >= levelCosts.Length)
            return 0;

        return Mathf.Max(0, levelCosts[levelIndex]);
    }

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(upgradeId))
            Debug.LogWarning($"UpgradeDefinition '{name}' has no upgradeId.", this);
    }
}
