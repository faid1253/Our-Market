using UnityEngine;

/// <summary>
/// In-world paid construction marker (spec §10.2). Stand on it: after the
/// zone's 0.5 s activation, money flows every 0.05 s into the
/// <see cref="ConstructionProject"/>. Leaving or running out of money keeps
/// what was paid. When fully paid the marker hides, the built object grows
/// in over buildDuration (~1.5 s) and is then fully enabled.
///
/// The ProximityZone on this GameObject must be Continuous, delay 0.5,
/// interval 0.05, and allow several ticks per frame (so a slow frame rate
/// cannot stretch funding past 5 s).
/// </summary>
[RequireComponent(typeof(ProximityZone))]
public class ConstructionZone : MonoBehaviour
{
    [Header("Project")]
    [Tooltip("Stable ID for saves. Never change after release.")]
    [SerializeField] private string projectId = "";
    [Tooltip("Name shown above the price, e.g. \"Shop\".")]
    [SerializeField] private string displayName = "";
    [Min(0)] [SerializeField] private int cost = 50;
    [Range(1f, 2f)] [SerializeField] private float buildDuration = 1.5f;
    [SerializeField] private bool startLocked = false;

    [Header("References")]
    [SerializeField] private MarketEconomy economy;
    [Tooltip("Marker visuals (pad, label, bar). Hidden once fully paid.")]
    [SerializeField] private GameObject marker;
    [Tooltip("Object enabled when construction completes (inactive until then).")]
    [SerializeField] private GameObject builtObject;
    [Tooltip("Objects switched off when construction completes (e.g. a wall replaced by a doorway).")]
    [SerializeField] private GameObject[] hideWhenBuilt = new GameObject[0];

    [Header("Marker display")]
    [SerializeField] private TextMesh label;
    [Tooltip("Scaled along local X from 0 to 1 with funding progress.")]
    [SerializeField] private Transform fillBar;

    private ProximityZone zone;
    private ConstructionProject project;
    private Vector3 builtScale = Vector3.one;
    private bool builtFinalized;
    private bool restoring;
    private bool hasPendingRestore;
    private int pendingPaid;
    private ConstructionState pendingState;

    public ConstructionProject Project => project;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? projectId : displayName;
    public string ProjectId => projectId;
    public GameObject BuiltObject => builtObject;
    public bool IsBuilt => project != null && project.State == ConstructionState.Built;

    /// <summary>
    /// Load path: applies saved progress silently (a finished build appears
    /// built, without animation or sound). Works before Awake too: the
    /// values are kept and applied when the project is created.
    /// </summary>
    public void RestoreSaved(int paid, ConstructionState state)
    {
        if (project == null)
        {
            hasPendingRestore = true;
            pendingPaid = paid;
            pendingState = state;
            return;
        }

        restoring = true;
        project.Restore(paid, state);
        restoring = false;
    }

    private void Awake()
    {
        zone = GetComponent<ProximityZone>();

        if (zone.Mode != ProximityMode.Continuous)
            Debug.LogWarning("ConstructionZone expects a Continuous ProximityZone.", this);

        project = new ConstructionProject(projectId, cost, buildDuration, startLocked);
        project.Changed += OnProjectChanged;

        if (builtObject != null)
        {
            builtScale = builtObject.transform.localScale;
            builtObject.SetActive(false);
        }

        if (hasPendingRestore)
        {
            hasPendingRestore = false;
            RestoreSaved(pendingPaid, pendingState);
        }

        if (economy == null)
            Debug.LogWarning("ConstructionZone has no economy; it cannot be funded.", this);

        RefreshMarker();
    }

    private void OnEnable()
    {
        if (zone == null)
            zone = GetComponent<ProximityZone>();

        zone.Ticked += OnTick;
        zone.TickCondition = CanFund;
    }

    private void OnDisable()
    {
        zone.Ticked -= OnTick;

        if (zone.TickCondition == (System.Func<PlayerCarryStack, bool>)CanFund)
            zone.TickCondition = null;
    }

    private void OnDestroy()
    {
        if (project != null)
            project.Changed -= OnProjectChanged;
    }

    private bool CanFund(PlayerCarryStack player)
    {
        return project.CanFund && economy != null && economy.Wallet.Money > 0;
    }

    private void OnTick(PlayerCarryStack player)
    {
        project.FundTick(economy.Wallet);
    }

    private void Update()
    {
        project.Advance(Time.deltaTime);

        if (project.State == ConstructionState.Building && builtObject != null)
        {
            // Visual only: grow in with a slight overshoot.
            builtObject.transform.localScale = builtScale * EaseOutBack(project.BuildProgress);
        }

        if (label != null && marker != null && marker.activeSelf)
        {
            Camera cam = Camera.main;
            if (cam != null)
                label.transform.rotation = cam.transform.rotation;
        }
    }

    private void OnProjectChanged(ConstructionProject changed)
    {
        switch (changed.State)
        {
            case ConstructionState.Building:
                if (marker != null) marker.SetActive(false);
                zone.enabled = false; // no more funding
                if (builtObject != null && !builtObject.activeSelf)
                {
                    builtObject.transform.localScale = Vector3.zero;
                    builtObject.SetActive(true);
                }
                break;

            case ConstructionState.Built:
                if (!builtFinalized)
                {
                    builtFinalized = true;
                    if (marker != null) marker.SetActive(false);
                    zone.enabled = false;
                    if (builtObject != null)
                    {
                        builtObject.transform.localScale = builtScale;
                        builtObject.SetActive(true);
                    }
                    if (hideWhenBuilt != null)
                        foreach (GameObject go in hideWhenBuilt)
                            if (go != null) go.SetActive(false);
                    if (!restoring)
                    {
                        Debug.Log("Built: " + projectId + " ($" + changed.Cost + ").");
                        GameAudio.Play(GameSfx.BuildComplete);
                    }
                }
                break;
        }

        RefreshMarker();
    }

    private void RefreshMarker()
    {
        if (label != null)
        {
            string price = project.State == ConstructionState.Locked
                ? "Locked"
                : "$" + project.Paid + " / $" + project.Cost;
            label.text = string.IsNullOrEmpty(displayName) ? price : displayName + "\n" + price;
        }

        if (fillBar != null)
        {
            Vector3 s = fillBar.localScale;
            s.x = Mathf.Max(0.0001f, project.FundedFraction);
            fillBar.localScale = s;
        }
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.4f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
