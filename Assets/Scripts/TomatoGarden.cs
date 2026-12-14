using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public class TomatoGarden : MonoBehaviour
{
    [Header("Harvest Settings")]
    [SerializeField] private float harvestInterval = 0.4f;

    private readonly Dictionary<PlayerCarryStack, float> timers =
        new Dictionary<PlayerCarryStack, float>();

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

        if (player != null && !timers.ContainsKey(player))
        {
            timers.Add(player, 0f);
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
            timers.Add(player, 0f);
        }

        if (player.IsFull)
            return;

        timers[player] += Time.fixedDeltaTime;

        if (timers[player] >= harvestInterval)
        {
            player.AddTomato();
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
}