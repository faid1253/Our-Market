using System;
using System.Collections.Generic;
using UnityEngine;

public enum CropState
{
    Empty,
    Planted,      // seedling: early growth after planting
    Growing,
    Ready,        // at least one ripe item waiting in ReadyStock
    Regenerating  // every ripe item picked; picked fruit regrowing
}

/// <summary>
/// Authoritative state of one planted plot. Plain C# (no GameObjects) so it
/// can be tested and saved directly. Grows on its own; the player is only
/// needed to plant (or the garden auto-plants) and to pick.
///
/// Lifecycle (owner decision 2026-12-14):
///   Empty → Planted → Growing → first maturity creates YieldPerCycle items.
///   From then on every picked item starts its own regrow timer
///   (RegrowTime); when it finishes, exactly one item ripens again. So if 3
///   of 6 are picked, those 3 regrow while the other 3 stay ripe.
///   State is Ready while anything is ripe, Regenerating while nothing is.
///   Crops with Regrows = false return to Empty when picked clean (replant).
///
/// Invariant while producing (regrowing crop):
///   ReadyQuantity + RegrowingCount == YieldPerCycle
/// Items are created only when a fruit ripens (first maturity or a regrow
/// timer) — never beyond that bound.
/// </summary>
public class CropPlot
{
    public CropDefinition Crop { get; }
    public CropState State { get; private set; } = CropState.Empty;

    /// <summary>Seconds grown in the first growth (Planted/Growing).</summary>
    public float GrowthElapsed { get; private set; }

    /// <summary>Ripe items waiting to be harvested.</summary>
    public ItemContainer ReadyStock { get; }

    /// <summary>Raised on every state change, harvest and ripened item.</summary>
    public event Action<CropPlot> Changed;

    // Elapsed regrow seconds per picked fruit, oldest first.
    private readonly List<float> regrowTimers = new List<float>();

    public CropPlot(CropDefinition crop)
    {
        Crop = crop;
        ReadyStock = new ItemContainer(
            (crop != null ? crop.name : "crop") + " ready",
            crop != null ? crop.YieldPerCycle : 0,
            crop != null ? crop.ProducedItem : null);
    }

    /// <summary>True once the plant has matured at least once (fruit slots exist).</summary>
    public bool IsProducing => State == CropState.Ready || State == CropState.Regenerating;

    public bool IsGrowing => State == CropState.Planted || State == CropState.Growing;

    public int ReadyQuantity => ReadyStock.Count;
    public int RegrowingCount => regrowTimers.Count;

    /// <summary>0..1 progress of the i-th regrowing fruit (0 = oldest, most grown).</summary>
    public float RegrowFraction(int index)
    {
        if (index < 0 || index >= regrowTimers.Count || Crop == null)
            return 0f;

        return Mathf.Clamp01(regrowTimers[index] / Crop.RegrowTime);
    }

    /// <summary>0..1 growth of the plant itself (1 once it has matured).</summary>
    public float GrowthProgress
    {
        get
        {
            if (IsProducing) return 1f;
            if (!IsGrowing) return 0f;
            return Mathf.Clamp01(GrowthElapsed / Crop.GrowthTime);
        }
    }

    /// <summary>Extra items per cycle from upgrades.</summary>
    public int YieldBonus { get; private set; }

    /// <summary>Fruit slots on the plant (definition + upgrade bonus).</summary>
    public int YieldPerCycle => (Crop != null ? Crop.YieldPerCycle : 0) + YieldBonus;

    /// <summary>Adds fruit slots (upgrades). New slots start regrowing at once.</summary>
    public bool AddYieldBonus(int amount)
    {
        if (amount <= 0 || Crop == null)
            return false;

        YieldBonus += amount;
        ReadyStock.SetCapacity(YieldPerCycle);

        if (IsProducing && Crop.Regrows)
        {
            for (int i = 0; i < amount; i++)
                regrowTimers.Add(0f);
        }

        Changed?.Invoke(this);
        return true;
    }

    /// <summary>Elapsed seconds of every regrowing fruit (for saves).</summary>
    public float[] RegrowTimersSnapshot() => regrowTimers.ToArray();

    /// <summary>
    /// Load path: rebuilds this plot from saved values on a fresh, empty plot.
    /// Ripe items are re-created exactly once here; counts are clamped so a
    /// bad save cannot exceed the plant's fruit slots.
    /// </summary>
    public void Restore(CropState state, float growthElapsed, int ready, float[] regrowing, int yieldBonus)
    {
        if (Crop == null)
            return;

        YieldBonus = Mathf.Max(0, yieldBonus);
        ReadyStock.SetCapacity(YieldPerCycle);
        while (ItemTransfer.TryConsume(ReadyStock, Crop.ProducedItem)) { }
        regrowTimers.Clear();
        GrowthElapsed = 0f;

        bool producing = state == CropState.Ready || state == CropState.Regenerating;
        if (!producing)
        {
            if (state == CropState.Planted || state == CropState.Growing)
                GrowthElapsed = Mathf.Clamp(growthElapsed, 0f, Crop.GrowthTime);
            State = state;
            Changed?.Invoke(this);
            return;
        }

        ready = Mathf.Clamp(ready, 0, YieldPerCycle);
        for (int i = 0; i < ready; i++)
            ItemTransfer.TryProduce(ReadyStock, Crop.ProducedItem);

        if (Crop.Regrows)
        {
            // Keep ripe + regrowing == slots; oldest (most grown) first.
            int need = YieldPerCycle - ready;
            for (int i = 0; i < need; i++)
            {
                float t = regrowing != null && i < regrowing.Length ? regrowing[i] : 0f;
                regrowTimers.Add(Mathf.Clamp(t, 0f, Crop.RegrowTime));
            }
            regrowTimers.Sort((a, b) => b.CompareTo(a));
        }

        State = ready > 0 ? CropState.Ready : (Crop.Regrows ? CropState.Regenerating : CropState.Empty);
        Changed?.Invoke(this);
    }

    public bool TryPlant()
    {
        if (State != CropState.Empty || Crop == null || Crop.ProducedItem == null)
            return false;

        GrowthElapsed = 0f;
        regrowTimers.Clear();
        SetState(CropState.Planted);
        return true;
    }

    /// <summary>Advances growth and regrowth. Safe to call every frame in any state.</summary>
    public void Advance(float deltaTime)
    {
        if (deltaTime <= 0f || Crop == null)
            return;

        if (IsGrowing)
        {
            GrowthElapsed += deltaTime;

            if (State == CropState.Planted && GrowthProgress >= Crop.SeedlingFraction)
                SetState(CropState.Growing);

            if (GrowthElapsed >= Crop.GrowthTime)
                Mature();

            return;
        }

        if (!IsProducing || regrowTimers.Count == 0)
            return;

        int ripened = 0;
        for (int i = 0; i < regrowTimers.Count; i++)
            regrowTimers[i] += deltaTime;

        // Oldest first: ripen every finished fruit, one real item each.
        while (regrowTimers.Count > 0 && regrowTimers[0] >= Crop.RegrowTime)
        {
            regrowTimers.RemoveAt(0);
            if (ItemTransfer.TryProduce(ReadyStock, Crop.ProducedItem))
                ripened++;
        }

        if (ripened > 0)
        {
            if (State != CropState.Ready)
                SetState(CropState.Ready);
            else
                Changed?.Invoke(this);
        }
    }

    /// <summary>Moves one ripe item into <paramref name="destination"/>.</summary>
    public bool TryHarvestOne(ItemContainer destination)
    {
        if (State != CropState.Ready)
            return false;

        if (!ItemTransfer.TryMove(ReadyStock, destination, Crop.ProducedItem))
            return false;

        if (Crop.Regrows)
            regrowTimers.Add(0f); // the picked fruit starts regrowing now

        if (ReadyStock.IsEmpty)
        {
            if (Crop.Regrows)
                SetState(CropState.Regenerating);
            else
            {
                GrowthElapsed = 0f;
                SetState(CropState.Empty);
            }
        }
        else
        {
            Changed?.Invoke(this);
        }

        return true;
    }

    private void Mature()
    {
        GrowthElapsed = 0f;
        regrowTimers.Clear();

        // First ripening: fill every fruit slot.
        for (int i = 0; i < YieldPerCycle; i++)
            ItemTransfer.TryProduce(ReadyStock, Crop.ProducedItem);

        SetState(CropState.Ready);
    }

    private void SetState(CropState next)
    {
        State = next;
        Changed?.Invoke(this);
    }
}
