using System;
using UnityEngine;

public enum ConstructionState
{
    Locked,        // not offered yet (progression)
    Available,     // offered, nothing paid
    PartlyFunded,  // some money paid; kept on exit / out of money
    Building,      // fully paid; construction animation running
    Built
}

/// <summary>
/// Authoritative state of one paid construction (plain C#, saveable).
///
/// Funding contract (spec §10.2, CLAUDE.md — must not drift):
///   perTick = max(1, ceil(originalCost / 90))   (integer math)
///   payment = min(perTick, remaining, availableMoney)
/// The rate always uses the ORIGINAL cost, however much is already paid.
/// Money moves only through <see cref="Wallet.TrySpend"/>, so the balance
/// can never go negative, and <see cref="Paid"/> can never exceed
/// <see cref="Cost"/>.
/// </summary>
public class ConstructionProject
{
    public const int FundingTicks = 90;

    public string Id { get; }
    public int Cost { get; }
    public int Paid { get; private set; }
    public ConstructionState State { get; private set; }
    public float BuildDuration { get; }
    public float BuildElapsed { get; private set; }

    public event Action<ConstructionProject> Changed;

    public ConstructionProject(string id, int cost, float buildDuration, bool startLocked = false)
    {
        Id = id;
        Cost = Math.Max(0, cost);
        BuildDuration = Mathf.Max(0f, buildDuration);
        State = startLocked ? ConstructionState.Locked : ConstructionState.Available;
    }

    public int Remaining => Cost - Paid;
    public int PerTick => ComputePerTick(Cost);
    public bool CanFund => State == ConstructionState.Available || State == ConstructionState.PartlyFunded;
    public float FundedFraction => Cost > 0 ? (float)Paid / Cost : 1f;
    public float BuildProgress =>
        State == ConstructionState.Built ? 1f :
        State == ConstructionState.Building ? (BuildDuration > 0f ? Mathf.Clamp01(BuildElapsed / BuildDuration) : 1f) : 0f;

    /// <summary>max(1, ceil(cost / 90)) without floating point or overflow.</summary>
    public static int ComputePerTick(int cost)
    {
        if (cost <= 0)
            return 1;

        int perTick = cost / FundingTicks + (cost % FundingTicks != 0 ? 1 : 0);
        return Math.Max(1, perTick);
    }

    public void Unlock()
    {
        if (State != ConstructionState.Locked)
            return;

        State = ConstructionState.Available;
        Changed?.Invoke(this);
    }

    /// <summary>
    /// One funding tick from <paramref name="wallet"/>. Returns the amount
    /// actually paid (0 when nothing could be paid).
    /// </summary>
    public int FundTick(Wallet wallet)
    {
        if (!CanFund || wallet == null)
            return 0;

        if (Remaining <= 0)
        {
            StartBuilding(); // zero-cost project
            return 0;
        }

        int payment = Math.Min(PerTick, Math.Min(Remaining, wallet.Money));
        if (payment <= 0 || !wallet.TrySpend(payment))
            return 0;

        Paid += payment;

        if (Paid >= Cost)
            StartBuilding();
        else
        {
            State = ConstructionState.PartlyFunded;
            Changed?.Invoke(this);
        }

        return payment;
    }

    /// <summary>Advances the construction animation timer. Safe in any state.</summary>
    public void Advance(float deltaTime)
    {
        if (State != ConstructionState.Building || deltaTime <= 0f)
            return;

        BuildElapsed += deltaTime;

        if (BuildElapsed >= BuildDuration)
        {
            BuildElapsed = BuildDuration;
            State = ConstructionState.Built;
        }

        Changed?.Invoke(this);
    }

    /// <summary>Restores saved progress (Phase 7). Clamps bad data.</summary>
    public void Restore(int paid, ConstructionState state)
    {
        Paid = Mathf.Clamp(paid, 0, Cost);

        if (state == ConstructionState.Building || state == ConstructionState.Built || Paid >= Cost)
        {
            Paid = Cost;
            State = ConstructionState.Built; // never replay a finished build
            BuildElapsed = BuildDuration;
        }
        else if (state == ConstructionState.Locked)
            State = ConstructionState.Locked;
        else
            State = Paid > 0 ? ConstructionState.PartlyFunded : ConstructionState.Available;

        Changed?.Invoke(this);
    }

    private void StartBuilding()
    {
        Paid = Cost;
        BuildElapsed = 0f;
        State = BuildDuration > 0f ? ConstructionState.Building : ConstructionState.Built;
        Changed?.Invoke(this);
    }
}
