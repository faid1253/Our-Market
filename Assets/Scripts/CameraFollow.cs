using UnityEngine;

/// <summary>
/// Fixed-angle follow camera in the style of idle-arcade store games:
/// a steep three-quarter view that never rotates, follows the player's
/// position smoothly, and frames the player below screen centre so more
/// of the market is visible ahead.
///
/// Rotation comes only from <see cref="pitch"/> and <see cref="yaw"/>; the
/// player's facing never affects it. Zoom (orthographic size or FOV) is
/// separate from angle. Works with orthographic and perspective cameras.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Tooltip("Height above the target's pivot that is framed (e.g. chest of the character).")]
    [SerializeField] private float focusHeight = 1f;

    [Header("Angle (fixed)")]
    [Tooltip("Degrees down from horizontal. ~50 = steep three-quarter view; 90 = top-down.")]
    [Range(10f, 89f)]
    [SerializeField] private float pitch = 50f;

    [Tooltip("Degrees around the vertical axis. 0 looks straight toward +Z (the back of the market).")]
    [Range(-180f, 180f)]
    [SerializeField] private float yaw = 5f;

    [Tooltip("Distance from the focus point along the view direction. Sets perspective size on screen; " +
             "for orthographic it only needs to keep the scene inside the clip planes.")]
    [Min(1f)]
    [SerializeField] private float distance = 20f;

    [Header("Zoom")]
    [Tooltip("Orthographic only: half the visible height in world units. Bigger = more world visible.")]
    [Min(0.5f)]
    [SerializeField] private float orthographicSize = 6f;

    [Tooltip("Perspective only: vertical field of view.")]
    [Range(5f, 90f)]
    [SerializeField] private float perspectiveFieldOfView = 35f;

    [Header("Framing")]
    [Tooltip("Where the focus point sits on screen, 0 = bottom, 1 = top. Below 0.5 shows more world ahead.")]
    [Range(0.1f, 0.9f)]
    [SerializeField] private float playerScreenHeight = 0.4f;

    [Header("Follow")]
    [Tooltip("Higher = snappier follow. Exponential smoothing, frame-rate independent.")]
    [Min(0f)]
    [SerializeField] private float followSmoothness = 6f;

    private Camera cameraComponent;

    public Quaternion FixedRotation => Quaternion.Euler(pitch, yaw, 0f);

    private void Awake()
    {
        cameraComponent = GetComponent<Camera>();
    }

    private void Start()
    {
        if (target == null)
        {
            Debug.LogWarning("CameraFollow: No player target assigned!", this);
            return;
        }

        SnapToTarget();
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        ApplyZoom();

        float smoothing = 1f - Mathf.Exp(-followSmoothness * Time.deltaTime);

        transform.position = Vector3.Lerp(transform.position, GetDesiredPosition(), smoothing);

        // Fixed orientation, independent of the player.
        transform.rotation = FixedRotation;
    }

    /// <summary>Places the camera at its follow position immediately (also usable in Edit Mode).</summary>
    [ContextMenu("Snap To Target")]
    public void SnapToTarget()
    {
        if (target == null)
            return;

        if (cameraComponent == null)
            cameraComponent = GetComponent<Camera>();

        ApplyZoom();
        transform.rotation = FixedRotation;
        transform.position = GetDesiredPosition();
    }

    /// <summary>
    /// Camera position that puts the focus point at the configured screen
    /// height: back off along the view direction, then shift along the
    /// camera's up axis by the framing offset.
    /// </summary>
    public Vector3 GetDesiredPosition()
    {
        Quaternion rotation = FixedRotation;
        Vector3 forward = rotation * Vector3.forward;
        Vector3 up = rotation * Vector3.up;

        Vector3 focus = target.position + Vector3.up * focusHeight;

        // Point at screen fraction h is (h - 0.5) * visibleHeight above centre.
        float framingOffset = (playerScreenHeight - 0.5f) * VisibleHeightAtFocus();

        return focus - forward * distance - up * framingOffset;
    }

    private float VisibleHeightAtFocus()
    {
        if (cameraComponent != null && !cameraComponent.orthographic)
            return 2f * distance * Mathf.Tan(perspectiveFieldOfView * 0.5f * Mathf.Deg2Rad);

        return 2f * orthographicSize;
    }

    private void ApplyZoom()
    {
        if (cameraComponent == null)
            return;

        if (cameraComponent.orthographic)
            cameraComponent.orthographicSize = orthographicSize;
        else
            cameraComponent.fieldOfView = perspectiveFieldOfView;
    }
}
