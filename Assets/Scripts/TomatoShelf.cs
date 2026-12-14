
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

    private readonly Dictionary<PlayerCarryStack, float> timers =
        new Dictionary<PlayerCarryStack, float>();

    public int StoredTomatoes => storedTomatoes;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;

        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerCarryStack player =
            other.GetComponentInParent<PlayerCarryStack>();

        if (player != null)
        {
            timers[player] = 0f;
        }
    }

    private void OnTriggerStay(Collider other)
    {
        PlayerCarryStack player =
            other.GetComponentInParent<PlayerCarryStack>();

        if (player == null)
            return;

        if (!timers.ContainsKey(player))
        {
            timers[player] = 0f;
        }

        // Stop stocking when the player's stack is empty
        // or when the shelf is full.
        if (player.IsEmpty || storedTomatoes >= shelfCapacity)
            return;

        timers[player] += Time.fixedDeltaTime;

        if (timers[player] >= depositInterval)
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

            timers[player] = 0f;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerCarryStack player =
            other.GetComponentInParent<PlayerCarryStack>();

        if (player != null)
        {
            timers.Remove(player);
        }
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
