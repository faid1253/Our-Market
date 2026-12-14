using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows the wallet balance. Reads the real <see cref="Wallet"/> on every
/// change; keeps no count of its own. (Placeholder HUD until Phase 6 UI.)
/// </summary>
public class MoneyHud : MonoBehaviour
{
    [SerializeField] private MarketEconomy economy;
    [SerializeField] private Text label;
    [SerializeField] private string prefix = "$ ";

    [Header("Change feedback")]
    [SerializeField] private float punchScale = 1.25f;
    [SerializeField] private float punchDuration = 0.25f;

    private float punchTimer;

    private void OnEnable()
    {
        if (economy == null || label == null)
        {
            Debug.LogWarning("MoneyHud needs an economy and a label.", this);
            return;
        }

        economy.Wallet.Changed += OnChanged;
        Refresh();
    }

    private void OnDisable()
    {
        if (economy != null)
            economy.Wallet.Changed -= OnChanged;
    }

    private void Update()
    {
        if (punchTimer <= 0f || label == null)
            return;

        punchTimer -= Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(punchTimer / punchDuration);
        label.transform.localScale = Vector3.one * Mathf.Lerp(1f, punchScale, t);
    }

    private void OnChanged(Wallet wallet, int delta)
    {
        Refresh();

        if (delta > 0)
            punchTimer = punchDuration;
    }

    private void Refresh()
    {
        label.text = prefix + economy.Wallet.Money;
    }
}
