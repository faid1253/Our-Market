using UnityEngine;

/// <summary>
/// Scene owner of the market's <see cref="Wallet"/>. Checkout pays into it;
/// construction funding (Phase 4) will spend from it. Not a static
/// singleton (Domain Reload is disabled): reference it in the Inspector.
/// </summary>
public class MarketEconomy : MonoBehaviour
{
    [Min(0)] [SerializeField] private int startingMoney = 0;

    private Wallet wallet;

    public Wallet Wallet => wallet ?? (wallet = new Wallet(startingMoney));
}
