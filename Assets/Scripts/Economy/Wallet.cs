using System;

/// <summary>
/// Authoritative money balance (plain C#, saveable). Money only changes
/// through <see cref="TryAdd"/> and <see cref="TrySpend"/>; the balance can
/// never go negative or overflow.
/// </summary>
public class Wallet
{
    public int Money { get; private set; }

    /// <summary>Raised after every change with (wallet, signed delta).</summary>
    public event Action<Wallet, int> Changed;

    public Wallet(int startingMoney = 0)
    {
        Money = Math.Max(0, startingMoney);
    }

    public bool TryAdd(int amount)
    {
        if (amount <= 0 || Money > int.MaxValue - amount)
            return false;

        Money += amount;
        Changed?.Invoke(this, amount);
        return true;
    }

    public bool TrySpend(int amount)
    {
        if (amount <= 0 || amount > Money)
            return false;

        Money -= amount;
        Changed?.Invoke(this, -amount);
        return true;
    }
}
