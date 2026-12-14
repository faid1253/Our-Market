using UnityEngine;

public enum AnimalLook
{
    Chicken,
    Cow
}

/// <summary>
/// Species data (expansion spec §6): what an animal eats, what it gives and
/// how fast. Tuning lives here, not in code.
/// </summary>
[CreateAssetMenu(fileName = "NewAnimal", menuName = "Our Market/Animal Definition")]
public class AnimalDefinition : ScriptableObject
{
    [Tooltip("Stable ID used by saves. Never change after release.")]
    [SerializeField] private string speciesId = "";
    [SerializeField] private string displayName = "";
    [SerializeField] private AnimalLook look = AnimalLook.Chicken;

    [Header("Feeding")]
    [SerializeField] private ItemDefinition feedItem;
    [Tooltip("Production cycles one feed item pays for (e.g. 1 bag → 3 eggs).")]
    [Min(1)] [SerializeField] private int cyclesPerFeed = 3;

    [Header("Production")]
    [SerializeField] private ItemDefinition producedItem;
    [Tooltip("Seconds from eating to producing one item (per animal).")]
    [Min(0.5f)] [SerializeField] private float productionSeconds = 12f;
    [Tooltip("Seconds the animal spends at the trough at the start of a cycle (visual; counts toward productionSeconds).")]
    [Min(0f)] [SerializeField] private float eatSeconds = 1.5f;

    [Header("Movement (visual)")]
    [Min(0.1f)] [SerializeField] private float walkSpeed = 0.8f;
    [Min(0.1f)] [SerializeField] private float bodyScale = 1f;

    public string SpeciesId => speciesId;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public AnimalLook Look => look;
    public ItemDefinition FeedItem => feedItem;
    public int CyclesPerFeed => cyclesPerFeed;
    public ItemDefinition ProducedItem => producedItem;
    public float ProductionSeconds => productionSeconds;
    public float EatSeconds => Mathf.Min(eatSeconds, productionSeconds * 0.5f);
    public float WalkSpeed => walkSpeed;
    public float BodyScale => bodyScale;
}
