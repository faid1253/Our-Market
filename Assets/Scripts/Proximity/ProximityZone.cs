using System;
using System.Collections.Generic;
using UnityEngine;

public enum ProximityMode
{
    /// <summary>Activated once per genuine new entry (checkout).</summary>
    EnterOnce,

    /// <summary>Activated once after continuous presence for activationDelay (plant, harvest).</summary>
    Dwell,

    /// <summary>After activationDelay, ticks every tickInterval while present (stocking, funding).</summary>
    Continuous
}

/// <summary>
/// Event-driven proximity trigger shared by all world stations. Put it on
/// the trigger GameObject; station scripts subscribe to its events and do
/// the gameplay. Each player is tracked once regardless of how many of
/// their colliders overlap (see <see cref="PlayerZoneOccupancy"/>), and
/// every player has independent timers.
///
/// Continuous mode: the first tick fires the moment activationDelay is
/// reached, then one every tickInterval. With delay 0.5 and interval 0.05,
/// tick 90 lands at 4.95 s.
/// </summary>
[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public class ProximityZone : MonoBehaviour
{
    [SerializeField] private ProximityMode mode = ProximityMode.Continuous;

    [Tooltip("Dwell: presence needed to activate. Continuous: presence before the first tick. Ignored by EnterOnce.")]
    [Min(0f)]
    [SerializeField] private float activationDelay = 0f;

    [Tooltip("Continuous only: seconds between ticks.")]
    [Min(0.01f)]
    [SerializeField] private float tickInterval = 0.5f;

    [Tooltip("Continuous only: most ticks allowed in one frame. 1 = never burst after a hitch; " +
             "raise it where the total rate must hold at low frame rates (construction funding).")]
    [Min(1)]
    [SerializeField] private int maxTicksPerFrame = 1;

    private class PlayerState
    {
        public float EnterTime; // Time.time (= fixedTime) of the entry callback
        public bool Activated;
        public float TickTimer;
    }

    private readonly PlayerZoneOccupancy occupancy = new PlayerZoneOccupancy();

    private readonly Dictionary<PlayerCarryStack, PlayerState> states =
        new Dictionary<PlayerCarryStack, PlayerState>();

    private readonly List<PlayerCarryStack> iterationBuffer = new List<PlayerCarryStack>();

    /// <summary>A player's first collider entered.</summary>
    public event Action<PlayerCarryStack> PlayerEntered;

    /// <summary>A player's last collider left (or was disabled/destroyed).</summary>
    public event Action<PlayerCarryStack> PlayerExited;

    /// <summary>EnterOnce: on entry. Dwell/Continuous: once the activation delay is met.</summary>
    public event Action<PlayerCarryStack> Activated;

    /// <summary>Continuous only: one discrete action is due.</summary>
    public event Action<PlayerCarryStack> Ticked;

    /// <summary>
    /// Continuous only: whether a tick may happen now (capacity, stock,
    /// money). While false the tick timer holds, so the next tick fires as
    /// soon as it becomes true. One owner per zone; null allows all ticks.
    /// </summary>
    public Func<PlayerCarryStack, bool> TickCondition { get; set; }

    public ProximityMode Mode => mode;
    public float ActivationDelay => activationDelay;
    public float TickInterval => tickInterval;

    /// <summary>Players currently inside, each listed once.</summary>
    public IReadOnlyList<PlayerCarryStack> Players => occupancy.Players;

    public bool Contains(PlayerCarryStack player) => occupancy.Contains(player);

    /// <summary>Seconds since this player's current entry (false if not inside).</summary>
    public bool TryGetPresenceTime(PlayerCarryStack player, out float seconds)
    {
        if (player != null && states.TryGetValue(player, out PlayerState state))
        {
            seconds = Time.time - state.EnterTime;
            return true;
        }

        seconds = 0f;
        return false;
    }

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;

        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        // Occupancy relies on OnTriggerStay every physics step; a sleeping
        // body could stop those callbacks.
        rb.sleepThreshold = 0f;
    }

    private void OnDisable()
    {
        // Unity re-sends OnTriggerEnter when the zone is re-enabled.
        // Treat everyone as gone so stations can clean up.
        iterationBuffer.Clear();
        iterationBuffer.AddRange(occupancy.Players);
        occupancy.Clear();
        states.Clear();

        for (int i = 0; i < iterationBuffer.Count; i++)
            PlayerExited?.Invoke(iterationBuffer[i]);

        iterationBuffer.Clear();
    }

    // Unity delivers trigger messages to disabled MonoBehaviours too; a
    // disabled zone must not track anyone (OnDisable already cleared it).
    private void OnTriggerEnter(Collider other)
    {
        if (!isActiveAndEnabled)
            return;

        HandleEntry(occupancy.AddCollider(other, Time.fixedTime));
    }

    private void OnTriggerStay(Collider other)
    {
        // Only refreshes the collider's "last seen" time (and catches a
        // missed enter); gameplay runs from Update.
        if (!isActiveAndEnabled)
            return;

        HandleEntry(occupancy.MarkSeen(other, Time.fixedTime));
    }

    private void OnTriggerExit(Collider other)
    {
        if (!isActiveAndEnabled)
            return;

        HandleExit(occupancy.RemoveCollider(other));
    }

    private void Update()
    {
        occupancy.PruneInvalid(Time.fixedTime, Time.fixedDeltaTime, HandleExit);

        if (mode == ProximityMode.EnterOnce || occupancy.PlayerCount == 0)
            return;

        // Handlers may change occupancy (e.g. disable the zone), so iterate a copy.
        iterationBuffer.Clear();
        iterationBuffer.AddRange(occupancy.Players);

        float dt = Time.deltaTime;

        for (int i = 0; i < iterationBuffer.Count; i++)
        {
            PlayerCarryStack player = iterationBuffer[i];

            if (!states.TryGetValue(player, out PlayerState state))
                continue;

            UpdatePlayer(player, state, dt);
        }

        iterationBuffer.Clear();
    }

    private void UpdatePlayer(PlayerCarryStack player, PlayerState state, float dt)
    {
        bool justActivated = false;

        if (!state.Activated)
        {
            // Measured from the entry time rather than summed frame deltas,
            // so a frame that began before the entry is not counted.
            float presence = Time.time - state.EnterTime;

            if (presence < activationDelay)
                return;

            state.Activated = true;
            justActivated = true;

            // First Continuous tick is due immediately on activation; carry
            // the overshoot so later ticks stay on the delay + k*interval grid.
            float overshoot = Mathf.Min(presence - activationDelay, tickInterval);
            state.TickTimer = tickInterval + overshoot;

            Activated?.Invoke(player);
        }

        if (mode != ProximityMode.Continuous || !IsStillTracked(player, state))
            return;

        if (!CanTick(player))
        {
            // Hold: keep any due tick pending, do not bank more time.
            state.TickTimer = Mathf.Min(state.TickTimer, tickInterval);
            return;
        }

        if (!justActivated)
            state.TickTimer += dt;

        int ticks = 0;

        while (state.TickTimer >= tickInterval && ticks < maxTicksPerFrame)
        {
            state.TickTimer -= tickInterval;
            ticks++;

            Ticked?.Invoke(player);

            if (!IsStillTracked(player, state) || !CanTick(player))
                return;
        }

        // Backlog beyond maxTicksPerFrame is dropped rather than burst later.
        if (state.TickTimer >= tickInterval)
            state.TickTimer = 0f;
    }

    private bool CanTick(PlayerCarryStack player)
    {
        return TickCondition == null || TickCondition(player);
    }

    private bool IsStillTracked(PlayerCarryStack player, PlayerState state)
    {
        return states.TryGetValue(player, out PlayerState current) && current == state;
    }

    private void HandleEntry(PlayerCarryStack entered)
    {
        if (entered == null)
            return;

        states[entered] = new PlayerState { EnterTime = Time.time };

        PlayerEntered?.Invoke(entered);

        if (mode == ProximityMode.EnterOnce)
        {
            states[entered].Activated = true;
            Activated?.Invoke(entered);
        }
    }

    private void HandleExit(PlayerCarryStack exited)
    {
        if (exited == null)
            return;

        states.Remove(exited);
        PlayerExited?.Invoke(exited);
    }
}
