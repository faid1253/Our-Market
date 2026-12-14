using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// In-world upgrade price pad. Each level is funded exactly like
/// construction (same <see cref="ConstructionProject"/> rules: 0.5 s
/// activation, 0.05 s ticks, max(1, ceil(cost/90)) per tick, partial
/// payments kept). When a level is paid its effect applies once, then the
/// pad shows the next level. To avoid accidental spending, a player who
/// was on the pad when a level completed must step off and back on before
/// paying for the next one. After the last level the pad shows MAX.
///
/// Uses the same ProximityZone setup as construction pads.
/// </summary>
[RequireComponent(typeof(ProximityZone))]
public class UpgradeZone : MonoBehaviour
{
    [SerializeField] private UpgradeDefinition definition;
    [SerializeField] private MarketEconomy economy;

    [Header("Targets (only the one matching the upgrade kind is used)")]
    [SerializeField] private PlayerCarryStack carryTarget;
    [SerializeField] private PlayerMovement movementTarget;
    [SerializeField] private GardenBed gardenTarget;

    [Header("Marker display")]
    [SerializeField] private GameObject fundingVisuals;
    [SerializeField] private TextMesh titleLabel;
    [SerializeField] private TextMesh priceLabel;
    [SerializeField] private Transform fillBar;

    private ProximityZone zone;
    private ConstructionProject project;
    private readonly HashSet<PlayerCarryStack> mustStepOff = new HashSet<PlayerCarryStack>();
    private bool restored;

    /// <summary>Levels bought so far (0 = none).</summary>
    public int Level { get; private set; }
    public bool IsMaxed => definition != null && Level >= definition.LevelCount;
    public ConstructionProject CurrentProject => project;
    public UpgradeDefinition Definition => definition;

    private void Awake()
    {
        zone = GetComponent<ProximityZone>();

        if (definition == null || economy == null)
            Debug.LogWarning("UpgradeZone needs a definition and an economy.", this);

        if (!restored)
            StartLevel();
    }

    /// <summary>
    /// Load path: re-applies <paramref name="level"/> bought levels silently
    /// and restores the partial payment on the next one. Garden-yield
    /// effects are not re-applied: the garden's own save already holds its
    /// fruit slots. Call once, on a fresh scene.
    /// </summary>
    public void RestoreSaved(int level, int paid)
    {
        if (definition == null)
            return;

        restored = true;
        level = Mathf.Clamp(level, 0, definition.LevelCount);

        for (int i = 0; i < level; i++)
        {
            Level++;
            if (definition.Kind != UpgradeKind.GardenYield)
                ApplyEffect();
        }

        StartLevel();

        if (project != null && paid > 0)
            project.Restore(Mathf.Min(paid, project.Cost - 1), ConstructionState.PartlyFunded);
    }

    private void OnEnable()
    {
        if (zone == null)
            zone = GetComponent<ProximityZone>();

        zone.Ticked += OnTick;
        zone.PlayerExited += OnPlayerExited;
        zone.TickCondition = CanFund;
    }

    private void OnDisable()
    {
        zone.Ticked -= OnTick;
        zone.PlayerExited -= OnPlayerExited;

        if (zone.TickCondition == (System.Func<PlayerCarryStack, bool>)CanFund)
            zone.TickCondition = null;

        mustStepOff.Clear();
    }

    private void OnDestroy()
    {
        if (project != null)
            project.Changed -= OnProjectChanged;
    }

    private void Update()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;

        if (titleLabel != null) titleLabel.transform.rotation = cam.transform.rotation;
        if (priceLabel != null) priceLabel.transform.rotation = cam.transform.rotation;
    }

    private bool CanFund(PlayerCarryStack player)
    {
        return project != null && project.CanFund &&
               economy != null && economy.Wallet.Money > 0 &&
               !mustStepOff.Contains(player);
    }

    private void OnTick(PlayerCarryStack player)
    {
        project.FundTick(economy.Wallet);
    }

    private void OnPlayerExited(PlayerCarryStack player)
    {
        mustStepOff.Remove(player);
    }

    private void StartLevel()
    {
        if (project != null)
            project.Changed -= OnProjectChanged;

        project = null;

        if (definition != null && !IsMaxed)
        {
            // Build duration 0: a level completes the moment it is fully paid.
            project = new ConstructionProject(definition.UpgradeId + "_L" + (Level + 1),
                definition.CostOfLevel(Level), 0f);
            project.Changed += OnProjectChanged;
        }

        RefreshMarker();
    }

    private void OnProjectChanged(ConstructionProject changed)
    {
        if (changed != project)
            return;

        if (changed.State == ConstructionState.Built)
        {
            ApplyLevel();
            return;
        }

        RefreshMarker();
    }

    private void ApplyLevel()
    {
        Level++;
        ApplyEffect();

        // Whoever is standing here must step off before paying again.
        IReadOnlyList<PlayerCarryStack> players = zone.Players;
        for (int i = 0; i < players.Count; i++)
            mustStepOff.Add(players[i]);

        string message = definition.DisplayName + " Lv " + Level + "!";
        Debug.Log("Upgrade bought: " + message);
        GameAudio.Play(GameSfx.Upgrade);
        FloatingText.Spawn(transform.position + Vector3.up * 1.6f, message, new Color(0.45f, 0.95f, 0.45f), 1.4f);

        StartLevel();
    }

    private void ApplyEffect()
    {
        float amount = definition.AmountPerLevel;
        int whole = Mathf.Max(1, Mathf.RoundToInt(amount));

        switch (definition.Kind)
        {
            case UpgradeKind.CarryCapacity:
                if (carryTarget != null) carryTarget.UpgradeCapacity(whole);
                else Debug.LogWarning("Carry upgrade has no target.", this);
                break;

            case UpgradeKind.MoveSpeed:
                if (movementTarget != null) movementTarget.AddMoveSpeed(amount);
                else Debug.LogWarning("Speed upgrade has no target.", this);
                break;

            case UpgradeKind.GardenYield:
                if (gardenTarget != null && gardenTarget.Plot != null) gardenTarget.Plot.AddYieldBonus(whole);
                else Debug.LogWarning("Garden upgrade has no target.", this);
                break;
        }
    }

    private void RefreshMarker()
    {
        if (definition == null)
            return;

        if (titleLabel != null)
            titleLabel.text = IsMaxed
                ? definition.DisplayName + " MAX"
                : definition.DisplayName + " Lv " + (Level + 1);

        if (fundingVisuals != null)
            fundingVisuals.SetActive(!IsMaxed);

        if (priceLabel != null)
            priceLabel.text = project != null ? "$" + project.Paid + " / $" + project.Cost : "";

        if (fillBar != null)
        {
            Vector3 s = fillBar.localScale;
            s.x = Mathf.Max(0.0001f, project != null ? project.FundedFraction : 1f);
            fillBar.localScale = s;
        }

        if (IsMaxed && zone != null)
            zone.enabled = false;
    }
}
