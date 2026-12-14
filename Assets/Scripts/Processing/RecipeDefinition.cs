using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>One ingredient or product line of a recipe: an item and how many.</summary>
[Serializable]
public class ItemAmount
{
    public ItemDefinition item;
    [Min(1)] public int count = 1;
}

/// <summary>
/// Declarative processing recipe (expansion spec §5.2): what goes in, what
/// comes out and how long it takes. Stations list the recipes they can run;
/// new products are new assets, not new station code.
/// </summary>
[CreateAssetMenu(fileName = "NewRecipe", menuName = "Our Market/Recipe Definition")]
public class RecipeDefinition : ScriptableObject
{
    [Tooltip("Stable ID used by saves. Never change after release.")]
    [SerializeField] private string recipeId = "";
    [SerializeField] private string displayName = "";

    [SerializeField] private List<ItemAmount> inputs = new List<ItemAmount>();
    [SerializeField] private List<ItemAmount> outputs = new List<ItemAmount>();

    [Min(0.1f)] [SerializeField] private float duration = 5f;

    [Tooltip("Free utility shown to the player, e.g. \"Water (free tap)\". No item is consumed for it.")]
    [SerializeField] private string utilityNote = "";

    [Tooltip("Verb shown while working, e.g. \"Milling\".")]
    [SerializeField] private string workingVerb = "Working";

    public string RecipeId => recipeId;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public IReadOnlyList<ItemAmount> Inputs => inputs;
    public IReadOnlyList<ItemAmount> Outputs => outputs;
    public float Duration => duration;
    public string UtilityNote => utilityNote;
    public string WorkingVerb => workingVerb;

    public int InputCountOf(ItemDefinition item)
    {
        int n = 0;
        foreach (ItemAmount a in inputs)
            if (a != null && a.item == item) n += a.count;
        return n;
    }

    public int TotalOutputCount
    {
        get
        {
            int n = 0;
            foreach (ItemAmount a in outputs)
                if (a != null && a.item != null) n += a.count;
            return n;
        }
    }

    public bool UsesInput(ItemDefinition item) => item != null && InputCountOf(item) > 0;

    /// <summary>True when <paramref name="container"/> holds every ingredient for one batch.</summary>
    public bool HasIngredients(ItemContainer container)
    {
        foreach (ItemAmount a in inputs)
            if (a != null && a.item != null && container.CountOf(a.item) < a.count)
                return false;
        return true;
    }

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(recipeId))
            Debug.LogWarning($"RecipeDefinition '{name}' has no recipeId.", this);
    }
}
