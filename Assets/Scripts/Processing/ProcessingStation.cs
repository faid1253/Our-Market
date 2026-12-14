using System;
using System.Collections.Generic;
using UnityEngine;

public enum StationState
{
    /// <summary>Nothing to do: no ingredients at all.</summary>
    Idle,
    /// <summary>Some ingredients, not enough for a batch.</summary>
    WaitingForIngredients,
    Processing,
    /// <summary>Ingredients ready but the output tray has no room.</summary>
    OutputBlocked
}

/// <summary>
/// Generic processing machine (expansion spec §5): grain mill, bakery oven,
/// feed mill, dairy processor. One class; each machine differs only in its
/// recipes, capacities and art.
///
/// Truth rules:
///   - Ingredients enter <see cref="Input"/> only through a real transfer
///     from a carrier (player stands in <c>inputZone</c>; one item per tick).
///     Only items the selected recipe uses are accepted.
///   - A batch starts automatically when the selected recipe's ingredients
///     are all present AND the output tray has room for the whole batch.
///     Ingredients are consumed exactly once, at batch start.
///   - Products are created exactly once, at batch end, into
///     <see cref="Output"/>, and stay there until collected (player stands
///     in <c>outputZone</c>). Room was reserved at start, so nothing is lost.
///   - Changing the selected recipe never touches accepted ingredients or
///     the running batch (it finishes with the recipe it started with).
/// Visual timing never affects any of this.
/// </summary>
public class ProcessingStation : MonoBehaviour
{
    [Tooltip("Stable ID for saves. Never change after release.")]
    [SerializeField] private string stationId = "";
    [SerializeField] private string displayName = "";

    [Header("Recipes")]
    [SerializeField] private List<RecipeDefinition> recipes = new List<RecipeDefinition>();
    [SerializeField] private int selectedRecipe;

    [Header("Buffers")]
    [Min(1)] [SerializeField] private int inputCapacity = 6;
    [Min(1)] [SerializeField] private int outputCapacity = 6;

    [Header("Proximity (players only)")]
    [SerializeField] private ProximityZone inputZone;
    [SerializeField] private ProximityZone outputZone;

    [Header("Views")]
    [SerializeField] private Transform inputPoint;
    [SerializeField] private Transform outputPoint;
    [SerializeField] private int viewColumns = 3;
    [SerializeField] private float viewSpacing = 0.32f;
    [SerializeField] private float viewLayerHeight = 0.3f;
    [SerializeField] private StationIndicator indicator;

    [Header("Working animation (visual only)")]
    [SerializeField] private Transform[] spinners = new Transform[0];
    [SerializeField] private Vector3 spinAxis = Vector3.up;
    [SerializeField] private float spinSpeed = 180f;
    [SerializeField] private Transform bobber;
    [SerializeField] private float bobAmount = 0.06f;
    [SerializeField] private Renderer glowRenderer;
    [SerializeField] private Color glowColor = new Color(1f, 0.55f, 0.15f);

    private ItemContainer input;
    private ItemContainer output;
    private readonly ItemViewList inputViews = new ItemViewList();
    private readonly ItemViewList outputViews = new ItemViewList();
    private RecipeDefinition activeRecipe;
    private float progress;
    private float spinVelocity;
    private Vector3 bobberBase;
    private MaterialPropertyBlock block;
    private Color glowBase = Color.white;
    private bool glowBaseKnown;

    public string StationId => stationId;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public IReadOnlyList<RecipeDefinition> Recipes => recipes;
    public RecipeDefinition SelectedRecipe =>
        recipes.Count > 0 ? recipes[Mathf.Clamp(selectedRecipe, 0, recipes.Count - 1)] : null;
    public int SelectedIndex => Mathf.Clamp(selectedRecipe, 0, Mathf.Max(0, recipes.Count - 1));
    public RecipeDefinition ActiveRecipe => activeRecipe;
    public float Progress => activeRecipe != null ? Mathf.Clamp01(progress / activeRecipe.Duration) : 0f;
    public float ProgressSeconds => progress;
    public int BatchesCompleted { get; private set; }

    public ItemContainer Input
    {
        get
        {
            if (input == null)
            {
                input = new ItemContainer(name + " input", inputCapacity);
                input.Changed += OnInputChanged;
            }
            return input;
        }
    }

    public ItemContainer Output
    {
        get
        {
            if (output == null)
            {
                output = new ItemContainer(name + " output", outputCapacity);
                output.Changed += OnOutputChanged;
            }
            return output;
        }
    }

    public StationState State
    {
        get
        {
            if (activeRecipe != null) return StationState.Processing;
            RecipeDefinition r = SelectedRecipe;
            if (r != null && r.HasIngredients(Input))
                return Output.FreeSpace < r.TotalOutputCount ? StationState.OutputBlocked : StationState.Idle;
            return Input.IsEmpty ? StationState.Idle : StationState.WaitingForIngredients;
        }
    }

    public event Action<ProcessingStation> BatchFinished;

    private void Awake()
    {
        _ = Input;
        _ = Output;
        block = new MaterialPropertyBlock();
        if (bobber != null) bobberBase = bobber.localPosition;

        if (recipes.Count == 0)
            Debug.LogWarning("ProcessingStation has no recipes.", this);
    }

    private void OnEnable()
    {
        if (inputZone != null)
        {
            inputZone.Ticked += OnInputTick;
            inputZone.TickCondition = CanTakeFrom;
        }
        if (outputZone != null)
        {
            outputZone.Ticked += OnOutputTick;
            outputZone.TickCondition = CanGiveTo;
        }
    }

    private void OnDisable()
    {
        if (inputZone != null)
        {
            inputZone.Ticked -= OnInputTick;
            if (inputZone.TickCondition == (Func<PlayerCarryStack, bool>)CanTakeFrom) inputZone.TickCondition = null;
        }
        if (outputZone != null)
        {
            outputZone.Ticked -= OnOutputTick;
            if (outputZone.TickCondition == (Func<PlayerCarryStack, bool>)CanGiveTo) outputZone.TickCondition = null;
        }
    }

    private void OnDestroy()
    {
        if (input != null) input.Changed -= OnInputChanged;
        if (output != null) output.Changed -= OnOutputChanged;
        inputViews.Clear();
        outputViews.Clear();
    }

    // ---------------- transfers (players via zones, helpers directly) ----------------

    /// <summary>True if one item of this kind would be accepted now.</summary>
    public bool Accepts(ItemDefinition item)
    {
        RecipeDefinition r = SelectedRecipe;
        return r != null && r.UsesInput(item) && Input.CanAccept(item);
    }

    /// <summary>Moves one accepted ingredient from <paramref name="source"/> into the input bin.</summary>
    public bool TryDepositFrom(ItemContainer source)
    {
        ItemDefinition item = source != null ? source.Top : null;
        return item != null && Accepts(item) && ItemTransfer.TryMove(source, Input, item);
    }

    /// <summary>Moves one finished product into <paramref name="destination"/>.</summary>
    public bool TryCollectInto(ItemContainer destination)
    {
        ItemDefinition item = Output.Top;
        return item != null && destination != null && ItemTransfer.TryMove(Output, destination, item);
    }

    private bool CanTakeFrom(PlayerCarryStack player) => player.Carried.Top != null && Accepts(player.Carried.Top);
    private void OnInputTick(PlayerCarryStack player) => TryDepositFrom(player.Carried);

    private bool CanGiveTo(PlayerCarryStack player) => Output.Top != null && player.Carried.CanAccept(Output.Top);
    private void OnOutputTick(PlayerCarryStack player) => TryCollectInto(player.Carried);

    /// <summary>Selects the recipe used for the next batch (menu). Never discards anything.</summary>
    public bool SelectRecipe(int index)
    {
        if (index < 0 || index >= recipes.Count)
            return false;
        selectedRecipe = index;
        return true;
    }

    // ---------------- simulation ----------------

    private void Update()
    {
        Advance(Time.deltaTime);
        Animate(Time.deltaTime);
        RefreshIndicator();
    }

    /// <summary>Runs the machine for <paramref name="deltaTime"/> seconds (also used for offline catch-up).</summary>
    public void Advance(float deltaTime)
    {
        float remaining = Mathf.Max(0f, deltaTime);
        int guard = 0;

        while (guard++ < 1000)
        {
            if (activeRecipe == null && !TryStartBatch())
                return;

            float need = activeRecipe.Duration - progress;
            if (remaining < need)
            {
                progress += remaining;
                return;
            }

            remaining -= need;
            FinishBatch();
        }
    }

    private bool TryStartBatch()
    {
        RecipeDefinition r = SelectedRecipe;
        if (r == null || !r.HasIngredients(Input) || Output.FreeSpace < r.TotalOutputCount)
            return false;

        // Consume every ingredient once. HasIngredients guaranteed they exist.
        foreach (ItemAmount a in r.Inputs)
            if (a != null && a.item != null)
                for (int i = 0; i < a.count; i++)
                    ItemTransfer.TryConsume(Input, a.item);

        activeRecipe = r;
        progress = 0f;
        if (Application.isPlaying) GameAudio.Play(GameSfx.MachineStart);
        return true;
    }

    private void FinishBatch()
    {
        RecipeDefinition r = activeRecipe;
        activeRecipe = null; // clear first: a batch completes once
        progress = 0f;

        foreach (ItemAmount a in r.Outputs)
            if (a != null && a.item != null)
                for (int i = 0; i < a.count; i++)
                    if (!ItemTransfer.TryProduce(Output, a.item))
                        Debug.LogWarning("ProcessingStation " + stationId + ": output full at completion (should be reserved).", this);

        BatchesCompleted++;
        if (Application.isPlaying) GameAudio.Play(GameSfx.MachineDone);
        BatchFinished?.Invoke(this);
    }

    // ---------------- save / load ----------------

    /// <summary>Restores saved state onto the fresh, empty station (load path). Items are created once.</summary>
    public void RestoreSaved(int selected, IList<ItemDefinition> inputItems, IList<ItemDefinition> outputItems,
        RecipeDefinition active, float activeProgress)
    {
        SelectRecipe(selected);

        foreach (ItemDefinition item in inputItems)
            if (item != null && !ItemTransfer.TryProduce(Input, item)) break;
        foreach (ItemDefinition item in outputItems)
            if (item != null && !ItemTransfer.TryProduce(Output, item)) break;

        if (active != null && recipes.Contains(active))
        {
            activeRecipe = active;
            progress = Mathf.Clamp(activeProgress, 0f, active.Duration * 0.999f);
        }
    }

    public RecipeDefinition FindRecipe(string recipeId)
    {
        foreach (RecipeDefinition r in recipes)
            if (r != null && r.RecipeId == recipeId) return r;
        return null;
    }

    // ---------------- views ----------------

    private void OnInputChanged(ItemContainer c) => inputViews.Sync(c.Items, inputPoint, GridPosition);
    private void OnOutputChanged(ItemContainer c) => outputViews.Sync(c.Items, outputPoint, GridPosition);

    private Vector3 GridPosition(int index)
    {
        int columns = Mathf.Max(1, viewColumns);
        int perLayer = columns * 2;
        int layer = index / perLayer;
        int inLayer = index % perLayer;
        int col = inLayer % columns;
        int row = inLayer / columns;
        return new Vector3((col - (columns - 1) / 2f) * viewSpacing, layer * viewLayerHeight, row * viewSpacing);
    }

    private void Animate(float dt)
    {
        bool working = activeRecipe != null;
        spinVelocity = Mathf.MoveTowards(spinVelocity, working ? spinSpeed : 0f, spinSpeed * 2f * dt);

        if (spinVelocity > 0.01f)
            foreach (Transform t in spinners)
                if (t != null) t.Rotate(spinAxis, spinVelocity * dt, Space.Self);

        if (bobber != null)
            bobber.localPosition = bobberBase + Vector3.up * (working ? Mathf.Abs(Mathf.Sin(Time.time * 9f)) * bobAmount : 0f);

        if (glowRenderer != null)
        {
            if (!glowBaseKnown)
            {
                glowBase = glowRenderer.sharedMaterial != null ? glowRenderer.sharedMaterial.color : Color.white;
                glowBaseKnown = true;
            }
            float pulse = working ? 0.65f + 0.35f * Mathf.Sin(Time.time * 6f) : 0f;
            glowRenderer.GetPropertyBlock(block);
            block.SetColor("_Color", Color.Lerp(glowBase, glowColor, pulse));
            glowRenderer.SetPropertyBlock(block);
        }
    }

    private void RefreshIndicator()
    {
        if (indicator == null)
            return;

        RecipeDefinition r = activeRecipe != null ? activeRecipe : SelectedRecipe;
        string ready = Output.Count > 0 ? "\n<b>" + Output.Count + " ready</b>" : "";

        switch (State)
        {
            case StationState.Processing:
                indicator.Set(r.WorkingVerb + "... " + Mathf.RoundToInt(Progress * 100f) + "%" + ready, Progress);
                break;
            case StationState.OutputBlocked:
                indicator.Set("Tray full! Collect " + ItemName(r, false) + ready, -1f);
                break;
            default:
                indicator.Set(NeedsText(r) + ready, -1f);
                break;
        }
    }

    private string NeedsText(RecipeDefinition r)
    {
        if (r == null) return "";
        string s = "";
        foreach (ItemAmount a in r.Inputs)
        {
            if (a == null || a.item == null) continue;
            if (s.Length > 0) s += " + ";
            s += Mathf.Min(Input.CountOf(a.item), a.count) + "/" + a.count + " " + a.item.DisplayName.ToLowerInvariant();
        }
        return "Needs " + s;
    }

    private static string ItemName(RecipeDefinition r, bool input)
    {
        IReadOnlyList<ItemAmount> list = r == null ? null : (input ? r.Inputs : r.Outputs);
        return list != null && list.Count > 0 && list[0].item != null ? list[0].item.DisplayName.ToLowerInvariant() : "items";
    }
}
