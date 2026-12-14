#hi 
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Camera Position")]
    [SerializeField] private float height = 5f;
    [SerializeField] private float horizontalDistance = 8f;
    [SerializeField] private float cameraYaw = 5f;

    [Header("Follow Settings")]
    [SerializeField] private float followSmoothness = 6f;

    [Header("Look Target")]
    [SerializeField] private float lookAtHeight = 1f;

    [Header("Camera Zoom")]
    [SerializeField] private float orthographicSize = 3.5f;
    [SerializeField] private float perspectiveFieldOfView = 15f;

    private Camera cameraComponent;
    private Quaternion fixedRotation;

    private void Awake()
    {
        cameraComponent = GetComponent<Camera>();
    }

    private void Start()
    {
        if (target == null)
        {
            Debug.LogWarning(
                "CameraFollow: No player target assigned!",
                this
            );
            return;
        }

        UpdateCameraView();

        fixedRotation = CalculateFixedRotation();

        transform.position = GetDesiredPosition();
        transform.rotation = fixedRotation;
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        UpdateCameraView();

        fixedRotation = CalculateFixedRotation();

        Vector3 desiredPosition = GetDesiredPosition();

        float smoothing = 1f - Mathf.Exp(
            -followSmoothness * Time.deltaTime
        );

        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            smoothing
        );

        // Fixed orientation independent of the player.
        transform.rotation = fixedRotation;
    }

    private Vector3 GetDesiredPosition()
    {
        Quaternion yawRotation = Quaternion.Euler(
            0f,
            cameraYaw,
            0f
        );

        Vector3 backwardOffset =
            yawRotation * Vector3.back * horizontalDistance;

        return target.position
            + Vector3.up * height
            + backwardOffset;
    }

    private Quaternion CalculateFixedRotation()
    {
        Vector3 cameraPosition = GetDesiredPosition();

        Vector3 lookPosition =
            target.position + Vector3.up * lookAtHeight;

        Vector3 lookDirection =
            lookPosition - cameraPosition;

        return Quaternion.LookRotation(
            lookDirection,
            Vector3.up
        );
    }

    private void UpdateCameraView()
    {
        if (cameraComponent == null)
            return;

        if (cameraComponent.orthographic)
        {
            cameraComponent.orthographicSize =
                Mathf.Max(0.1f, orthographicSize);
        }
        else
        {
            cameraComponent.fieldOfView = Mathf.Clamp(
                perspectiveFieldOfView,
                1f,
                80f
            );
        }
    }
}
