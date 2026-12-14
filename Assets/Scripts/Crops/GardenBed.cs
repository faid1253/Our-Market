using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Garden station: owns one <see cref="CropPlot"/>. The plot grows on its
/// own every frame, with or without the player nearby. Proximity (no
/// buttons) is used for:
///   - planting: automatic as soon as the bed exists when autoPlant is on
///     (default, owner decision 2026-12-14); otherwise empty soil + standing
///     for plantDwell plants.
///   - Ready + standing for harvestDwell → collects one ripe item every
///     harvestInterval into the player's stack, until the stack is full or
///     the plant is picked clean. Uncollected ripe items stay on the plant.
///
/// Put on the trigger GameObject with a <see cref="ProximityZone"/> (any
/// mode; only its occupancy and presence time are used).
/// </summary>
[RequireComponent(typeof(ProximityZone))]
public class GardenBed : MonoBehaviour
{
    [Tooltip("Stable ID for saves. Never change after release.")]
    [SerializeField] private string gardenId = "";

    [SerializeField] private CropDefinition crop;

    [Tooltip("Plant automatically (and replant whenever empty) instead of waiting for the player to stand on the soil.")]
    [SerializeField] private bool autoPlant = true;

    [Tooltip("Optional visual for the plot. Keep it on a unit-scaled transform.")]
    [SerializeField] private CropPlotView view;

    private ProximityZone zone;
    private CropPlot plot;

    private readonly Dictionary<PlayerCarryStack, float> nextHarvestTime =
        new Dictionary<PlayerCarryStack, float>();

    public CropPlot Plot => plot;
    public string GardenId => gardenId;

    private void Awake()
    {
        zone = GetComponent<ProximityZone>();

        if (crop == null)
        {
            Debug.LogWarning("GardenBed has no crop assigned; it will do nothing.", this);
            return;
        }

        plot = new CropPlot(crop);

        if (view != null)
            view.Bind(plot);
    }

    private void OnEnable()
    {
        if (zone == null)
            zone = GetComponent<ProximityZone>();

        zone.PlayerExited += OnPlayerExited;
    }

    private void OnDisable()
    {
        zone.PlayerExited -= OnPlayerExited;
        nextHarvestTime.Clear();
    }

    private void Update()
    {
        if (plot == null)
            return;

        if (autoPlant && plot.State == CropState.Empty && plot.TryPlant())
            Debug.Log("Planted " + crop.name + ".");

        plot.Advance(Time.deltaTime);

        IReadOnlyList<PlayerCarryStack> players = zone.Players;

        for (int i = 0; i < players.Count; i++)
        {
            PlayerCarryStack player = players[i];

            if (!zone.TryGetPresenceTime(player, out float presence))
                continue;

            switch (plot.State)
            {
                case CropState.Empty:
                    if (presence >= crop.PlantDwell && plot.TryPlant())
                        Debug.Log("Planted " + crop.name + ".");
                    break;

                case CropState.Ready:
                    TryHarvest(player, presence);
                    break;
            }
        }
    }

    private void TryHarvest(PlayerCarryStack player, float presence)
    {
        if (presence < crop.HarvestDwell)
            return;

        if (nextHarvestTime.TryGetValue(player, out float next) && Time.time < next)
            return;

        if (!player.Carried.CanAccept(crop.ProducedItem))
            return;

        if (plot.TryHarvestOne(player.Carried))
        {
            nextHarvestTime[player] = Time.time + crop.HarvestInterval;

            Debug.Log(
                "Collected " + crop.ProducedItem.DisplayName.ToLowerInvariant() + "! Carrying: " +
                player.CurrentAmount + "/" + player.CarryCapacity +
                " (left on plant: " + plot.ReadyQuantity + ")"
            );
        }
    }

    private void OnPlayerExited(PlayerCarryStack player)
    {
        nextHarvestTime.Remove(player);
    }
}
