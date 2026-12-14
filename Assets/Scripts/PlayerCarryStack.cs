using System.Collections.Generic;
using UnityEngine;

public class PlayerCarryStack : MonoBehaviour
{
    [Header("Carry Settings")]
    [SerializeField] private int carryCapacity = 3;

    [Header("Visual Settings")]
    [SerializeField] private Transform carryPoint;
    [SerializeField] private GameObject tomatoPrefab;
    [SerializeField] private float stackSpacing = 0.35f;

    private readonly List<GameObject> carriedTomatoes =
        new List<GameObject>();

    public int CurrentAmount => carriedTomatoes.Count;

    public int CarryCapacity => carryCapacity;

    public bool IsFull => CurrentAmount >= carryCapacity;

    public bool IsEmpty => CurrentAmount == 0;

    public bool AddTomato()
    {
        if (IsFull || carryPoint == null || tomatoPrefab == null)
            return false;

        GameObject tomato = Instantiate(
            tomatoPrefab,
            carryPoint
        );

        tomato.transform.localPosition = new Vector3(
            0,
            CurrentAmount * stackSpacing,
            0
        );

        tomato.transform.localRotation = Quaternion.identity;

        // Carried tomatoes are visual objects.
        // They should not interfere with player movement.
        foreach (Collider col in tomato.GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        carriedTomatoes.Add(tomato);

        Debug.Log(
            "Collected tomato! Carrying: " +
            CurrentAmount + "/" + carryCapacity
        );

        return true;
    }

    public bool RemoveTomato()
    {
        if (IsEmpty)
            return false;

        int lastIndex = carriedTomatoes.Count - 1;

        GameObject tomato = carriedTomatoes[lastIndex];

        carriedTomatoes.RemoveAt(lastIndex);

        Destroy(tomato);

        return true;
    }

    public void UpgradeCapacity(int increase)
    {
        if (increase <= 0)
            return;

        carryCapacity += increase;

        Debug.Log(
            "New carrying capacity: " + carryCapacity
        );
    }
}