using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float rotationSpeed = 12f;

    private CharacterController controller;

    public float MoveSpeed => moveSpeed;

    /// <summary>Permanent speed increase (upgrades).</summary>
    public void AddMoveSpeed(float amount)
    {
        if (amount <= 0f)
            return;

        moveSpeed += amount;
        Debug.Log("New move speed: " + moveSpeed.ToString("0.##"));
    }

    private void Awake()
    {
        if (!TryGetComponent(out controller))
        {
            Debug.LogError(
                "PlayerMovement requires a CharacterController.", this
            );
        }
    }

    private void Update()
    {
        if (controller == null)
            return;

        float x = Input.GetAxisRaw("Horizontal");
        float z = Input.GetAxisRaw("Vertical");

        Vector3 direction = new Vector3(x, 0f, z).normalized;

        controller.SimpleMove(direction * moveSpeed);

        if (direction.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(direction, Vector3.up);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }
    }
}



