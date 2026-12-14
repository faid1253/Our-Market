
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public class TomatoShelf : MonoBehaviour
{
    [Header("Stock Settings")]
    [SerializeField] private int shelfCapacity = 20;
    [SerializeField] private float depositInterval = 0.15f;

    [Header("Display Settings")]
    [SerializeField] private GameObject tomatoPrefab;
    [SerializeField] private Transform displayPoint;

    [SerializeField] private int tomatoesPerRow = 5;

    [Header("Tomato Arrangement")]
    [SerializeField] private float horizontalSpacing = 0.25f;
    [SerializeField] private float depthSpacing = 0.18f;
    [SerializeField] private float rowHeight = 0.22f;

    private int storedTomatoes = 0;

    private readonly List<GameObject> displayedTomatoes =
        new List<GameObject>();

    // Counts each player once, however many of their colliders overlap.
    private readonly PlayerZoneOccupancy occupancy = new PlayerZoneOccupancy();

    private readonly Dictionary<PlayerCarryStack, float> timers =
        new Dictionary<PlayerCarryStack, float>();

    public int StoredTomatoes => storedTomatoes;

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
        occupancy.Clear();
        timers.Clear();
    }

    private void OnTriggerEnter(Collider other)
    {
        OnPlayerEntered(occupancy.AddCollider(other, Time.fixedTime));
    }

    private void OnTriggerStay(Collider other)
    {
        // Only refreshes the collider's "last seen" time; no gameplay here.
        OnPlayerEntered(occupancy.MarkSeen(other, Time.fixedTime));
    }

    private void OnPlayerEntered(PlayerCarryStack entered)
    {
        if (entered != null)
            timers[entered] = 0f;
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerCarryStack exited = occupancy.RemoveCollider(other);

        if (exited != null)
            timers.Remove(exited);
    }

    private void Update()
    {
        occupancy.PruneInvalid(Time.fixedTime, Time.fixedDeltaTime, OnPlayerPruned);

        // One timer step per player per frame, not per overlapping collider.
        IReadOnlyList<PlayerCarryStack> players = occupancy.Players;

        for (int i = 0; i < players.Count; i++)
        {
            PlayerCarryStack player = players[i];

            // Stop stocking when the player's stack is empty
            // or when the shelf is full.
            if (player.IsEmpty || storedTomatoes >= shelfCapacity)
                continue;

            float timer = timers[player] + Time.deltaTime;

            if (timer >= depositInterval)
            {
                if (player.RemoveTomato())
                {
                    storedTomatoes++;

                    SpawnDisplayTomato();

                    Debug.Log(
                        "Shelf stocked: " +
                        storedTomatoes + "/" + shelfCapacity
                    );
                }

                timer -= depositInterval;

                // No catch-up bursts after a frame hitch.
                if (timer >= depositInterval)
                    timer = 0f;
            }

            timers[player] = timer;
        }
    }

    private void OnPlayerPruned(PlayerCarryStack player)
    {
        timers.Remove(player);
    }

    private void SpawnDisplayTomato()
    {
        if (tomatoPrefab == null || displayPoint == null)
        {
            Debug.LogWarning(
                "Tomato prefab or display point is missing!",
                this
            );
            return;
        }

        // The next tomato's position in our display.
        int index = displayedTomatoes.Count;

        int columns = Mathf.Max(1, tomatoesPerRow);

        // Determine column and row.
        int column = index % columns;
        int row = index / columns;

        // Spread tomatoes evenly from left to right.
        float x = (
            column - (columns - 1) / 2f
        ) * horizontalSpacing;

        // Each row moves backward by an equal amount.
        float z = row * depthSpacing;

        // Each row rises by an equal amount.
        float y = row * rowHeight;

        // Create the visible tomato.
        GameObject tomato = Instantiate(
            tomatoPrefab,
            displayPoint
        );

        // Position the tomato in the slanted display.
        tomato.transform.localPosition =
            new Vector3(x, y, z);

        tomato.transform.localRotation =
            Quaternion.identity;

        // Disable tomato colliders so they don't
        // interfere with the player or other objects.
        foreach (Collider col in
                 tomato.GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        displayedTomatoes.Add(tomato);
    }
}
