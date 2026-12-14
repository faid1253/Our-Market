using System;
using UnityEngine;

public enum OnboardingStep
{
    BuildShop,
    BuildGarden,
    HarvestTomato,
    BuildShelf,
    StockShelf,
    BuildCounter,
    FirstSale,
    CollectCash,
    FirstUpgrade,
    Complete
}

/// <summary>
/// Starter journey (spec §3, §11): the plot starts empty; each step's
/// price pad appears only when that step is reached, and the guide shows
/// one short goal at a time:
///   build shop → build garden → harvest a tomato → build shelf → stock it
///   → build counter → first sale → collect the cash → first upgrade.
/// Customers stay off until shop, garden, shelf and counter are built
/// (the spawner also needs real shelf stock).
///
/// Progress is checked from real game state every frame, so steps already
/// satisfied are skipped immediately. <see cref="Step"/> is the value a
/// save will store; <see cref="RestoreStep"/> re-applies it (Phase 7).
/// </summary>
public class MarketProgression : MonoBehaviour
{
    [Header("Build pads (inactive until their step)")]
    [SerializeField] private ConstructionZone shopPad;
    [SerializeField] private ConstructionZone gardenPad;
    [SerializeField] private ConstructionZone shelfPad;
    [SerializeField] private ConstructionZone counterPad;

    [Tooltip("Shown after the first sale: upgrade pads, expansion pads.")]
    [SerializeField] private GameObject[] unlockAfterFirstSale;

    [Header("Game state")]
    [SerializeField] private PlayerCarryStack player;
    [SerializeField] private GardenBed starterGarden;
    [SerializeField] private DisplayShelf shelf;
    [SerializeField] private CheckoutStation checkout;
    [SerializeField] private CashPile cashPile;
    [SerializeField] private CustomerSpawner spawner;
    [SerializeField] private MarketEconomy economy;

    [Header("Guide")]
    [SerializeField] private GuideView guide;
    [SerializeField] private float completeMessageSeconds = 4f;

    private int moneyAtUpgradeStep;
    private float completeTimer;

    public OnboardingStep Step { get; private set; } = OnboardingStep.BuildShop;
    public event Action<MarketProgression> StepChanged;

    private void Start()
    {
        EnterStep(Step);
    }

    /// <summary>For save/load (Phase 7): jump to a saved step.</summary>
    public void RestoreStep(OnboardingStep step)
    {
        Step = step;
        EnterStep(step);

        // A returning player who finished onboarding sees no guide at all.
        if (step == OnboardingStep.Complete && guide != null)
        {
            completeTimer = 0f;
            guide.Hide();
        }
    }

    private void Update()
    {
        // Advance through every step that is already satisfied.
        int guard = 0;
        while (Step != OnboardingStep.Complete && IsDone(Step) && guard++ < 16)
        {
            Step++;
            EnterStep(Step);
        }

        if (Step == OnboardingStep.Complete && completeTimer > 0f)
        {
            completeTimer -= Time.deltaTime;
            if (completeTimer <= 0f && guide != null)
                guide.Hide();
        }

        UpdateSpawnerGates();
    }

    private bool IsDone(OnboardingStep step)
    {
        switch (step)
        {
            case OnboardingStep.BuildShop: return IsBuilt(shopPad);
            case OnboardingStep.BuildGarden: return IsBuilt(gardenPad);
            case OnboardingStep.HarvestTomato:
                return player != null && shelf != null &&
                       (player.Carried.CountOf(shelf.AcceptedItem) > 0 || shelf.Stock.Count > 0);
            case OnboardingStep.BuildShelf: return IsBuilt(shelfPad);
            case OnboardingStep.StockShelf:
                // A customer may already have taken the only tomato.
                return shelf != null && (shelf.Stock.Count > 0 || (checkout != null && checkout.TransactionsCompleted > 0));
            case OnboardingStep.BuildCounter: return IsBuilt(counterPad);
            case OnboardingStep.FirstSale: return checkout != null && checkout.TransactionsCompleted > 0;
            case OnboardingStep.CollectCash:
                // Normally reached right after a sale. After a reload with an
                // empty counter there is nothing to collect, so move on.
                return cashPile == null || cashPile.TotalCollected > 0 ||
                       (cashPile.Amount == 0 && (checkout == null || checkout.TransactionsCompleted == 0));
            case OnboardingStep.FirstUpgrade:
                // Any spending after the first sale (upgrade or expansion).
                return economy != null && SpentSinceUpgradeStep();
            default: return true;
        }
    }

    private void EnterStep(OnboardingStep step)
    {
        // Pads for this step and every earlier one are available; later ones stay hidden.
        ShowPad(shopPad, step >= OnboardingStep.BuildShop);
        ShowPad(gardenPad, step >= OnboardingStep.BuildGarden);
        ShowPad(shelfPad, step >= OnboardingStep.BuildShelf);
        ShowPad(counterPad, step >= OnboardingStep.BuildCounter);

        bool afterSale = step >= OnboardingStep.FirstUpgrade;
        if (unlockAfterFirstSale != null)
            foreach (GameObject go in unlockAfterFirstSale)
                if (go != null && go.activeSelf != afterSale)
                    go.SetActive(afterSale);

        if (step == OnboardingStep.FirstUpgrade && economy != null)
        {
            moneyAtUpgradeStep = economy.Wallet.Money;
            economy.Wallet.Changed -= OnWalletChanged;
            economy.Wallet.Changed += OnWalletChanged;
            spentAfterSale = false;
        }

        ShowGuide(step);
        StepChanged?.Invoke(this);
    }

    private bool spentAfterSale;

    private void OnWalletChanged(Wallet wallet, int delta)
    {
        if (delta < 0)
            spentAfterSale = true;
    }

    private bool SpentSinceUpgradeStep() => spentAfterSale;

    private void ShowGuide(OnboardingStep step)
    {
        if (guide == null)
            return;

        switch (step)
        {
            case OnboardingStep.BuildShop:
                guide.Show("Stand on the marker to build your shop", PadTransform(shopPad)); break;
            case OnboardingStep.BuildGarden:
                guide.Show("Build a tomato garden", PadTransform(gardenPad)); break;
            case OnboardingStep.HarvestTomato:
                guide.Show("Your tomatoes are growing - pick them when they turn red",
                    starterGarden != null ? starterGarden.transform : null); break;
            case OnboardingStep.BuildShelf:
                guide.Show("Build a shelf for your tomatoes", PadTransform(shelfPad)); break;
            case OnboardingStep.StockShelf:
                guide.Show("Stand at the shelf to stock your tomatoes",
                    shelf != null ? shelf.transform : null); break;
            case OnboardingStep.BuildCounter:
                guide.Show("Build the checkout counter", PadTransform(counterPad)); break;
            case OnboardingStep.FirstSale:
                guide.Show("Customers are coming! Stand behind the counter to serve them",
                    checkout != null ? checkout.transform : null); break;
            case OnboardingStep.CollectCash:
                guide.Show("Walk to the cash on the counter to collect it",
                    cashPile != null ? cashPile.transform : null); break;
            case OnboardingStep.FirstUpgrade:
                guide.Show("Spend your earnings on an upgrade or a new garden", null); break;
            case OnboardingStep.Complete:
                guide.Show("Your market is open!", null);
                completeTimer = completeMessageSeconds;
                break;
        }
    }

    private void UpdateSpawnerGates()
    {
        if (spawner == null)
            return;

        spawner.SetGates(IsBuilt(shopPad), IsBuilt(gardenPad), IsBuilt(shelfPad), IsBuilt(counterPad));
    }

    private static bool IsBuilt(ConstructionZone pad)
    {
        // Only a finished build counts, so the next step (and customers)
        // waits for the construction animation to end.
        return pad != null && pad.Project != null && pad.Project.State == ConstructionState.Built;
    }

    private static void ShowPad(ConstructionZone pad, bool visible)
    {
        if (pad == null)
            return;

        // The pad's root holds both the marker and the built object.
        GameObject root = pad.transform.parent != null ? pad.transform.parent.gameObject : pad.gameObject;
        if (visible && !root.activeSelf)
            root.SetActive(true);
        else if (!visible && root.activeSelf)
            root.SetActive(false);
    }

    private static Transform PadTransform(ConstructionZone pad)
    {
        return pad != null ? pad.transform : null;
    }

    private void OnDestroy()
    {
        if (economy != null)
            economy.Wallet.Changed -= OnWalletChanged;
    }
}
