using System;
using UnityEngine;

public enum CropState
{
    Empty,
    Planted,      // seedling: early growth after planting
    Growing,
    Ready,        // ripe produce waiting in ReadyStock
    Regenerating  // harvested out; regrowing without replanting
}

/// <summary>
/// Authoritative state of one planted plot. Plain C# (no GameObjects) so it
/// can be tested and saved directly.
///
/// Valid transitions only:
///   Empty → Planted (TryPlant)
///   Planted → Growing (growth passes seedlingFraction)
///   Planted/Growing/Regenerating → Ready (growth complete; yield created)
///   Ready → Regenerating or Empty (last ready item harvested)
///
/// Ripe produce is real: on maturity exactly YieldPerCycle (definition + upgrade bonus) items are created
/// in <see cref="ReadyStock"/> (the only creation point); harvesting moves
/// them to the player through <see cref="ItemTransfer.TryMove"/>.
/// </summary>
public class CropPlot
{
    public CropDefinition Crop { get; }
    public CropState State { get; private set; } = CropState.Empty;

    /// <summary>Seconds grown in the current Planted/Growing/Regenerating cycle.</summary>
    public float GrowthElapsed { get; private set; }

    /// <summary>Ripe items waiting to be harvested.</summary>
    public ItemContainer ReadyStock { get; }

    /// <summary>Raised on every state change and every harvested item.</summary>
    public event Action<CropPlot> Changed;

    public CropPlot(CropDefinition crop)
    {
        Crop = crop;
        ReadyStock = new ItemContainer(
            (crop != null ? crop.name : "crop") + " ready",
            crop != null ? crop.YieldPerCycle : 0,
            crop != null ? crop.ProducedItem : null);
    }

    public bool IsGrowing =>
        State == CropState.Planted || State == CropState.Growing || State == CropState.Regenerating;

    public float CycleDuration =>
        State == CropState.Regenerating ? Crop.RegrowTime : Crop.GrowthTime;

    /// <summary>0..1 growth of the current cycle (1 when Ready, 0 when Empty).</summary>
    public float GrowthProgress
    {
        get
        {
            if (State == CropState.Ready) return 1f;
            if (!IsGrowing) return 0f;
            return Mathf.Clamp01(GrowthElapsed / CycleDuration);
        }
    }

    public int ReadyQuantity => ReadyStock.Count;

    /// <summary>Extra items per cycle from upgrades.</summary>
    public int YieldBonus { get; private set; }

    /// <summary>Items created each time this plot matures.</summary>
    public int YieldPerCycle => (Crop != null ? Crop.YieldPerCycle : 0) + YieldBonus;

    /// <summary>Raises the yield of every future cycle (upgrades).</summary>
    public bool AddYieldBonus(int amount)
    {
        if (amount <= 0 || Crop == null)
            return false;

        YieldBonus += amount;
        ReadyStock.SetCapacity(YieldPerCycle);
        Changed?.Invoke(this);
        return true;
    }

    public bool TryPlant()
    {
        if (State != CropState.Empty || Crop == null || Crop.ProducedItem == null)
            return false;

        GrowthElapsed = 0f;
        SetState(CropState.Planted);
        return true;
    }

    /// <summary>Advances growth. Safe to call every frame in any state.</summary>
    public void Advance(float deltaTime)
    {
        if (!IsGrowing || deltaTime <= 0f)
            return;

        GrowthElapsed += deltaTime;

        if (State == CropState.Planted && GrowthProgress >= Crop.SeedlingFraction)
            SetState(CropState.Growing);

        if (GrowthElapsed >= CycleDuration)
            Mature();
    }

    /// <summary>Moves one ripe item into <paramref name="destination"/>.</summary>
    public bool TryHarvestOne(ItemContainer destination)
    {
        if (State != CropState.Ready)
            return false;

        if (!ItemTransfer.TryMove(ReadyStock, destination, Crop.ProducedItem))
            return false;

        if (ReadyStock.IsEmpty)
        {
            GrowthElapsed = 0f;
            SetState(Crop.Regrows ? CropState.Regenerating : CropState.Empty);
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

        // The single point where this crop creates items: a bounded yield.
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
