using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Floating touch joystick for the left side of the screen (spec §12).
/// Put on a transparent, raycastable Image covering the touch area. Where
/// the finger lands, the stick appears; dragging sets <see cref="Value"/>
/// (length 0..1); lifting the finger resets it. Only one finger drives it.
///
/// Shown on touch devices; on desktop it is turned off unless
/// <see cref="showOnDesktop"/> is set (mouse drag then works for testing).
/// Keyboard movement always keeps working.
/// </summary>
public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] private RectTransform background;
    [SerializeField] private RectTransform handle;

    [Tooltip("Stick travel in canvas units.")]
    [SerializeField] private float radius = 110f;

    [Tooltip("Input below this fraction of the radius counts as zero.")]
    [Range(0f, 0.5f)] [SerializeField] private float deadZone = 0.12f;

    [SerializeField] private bool showOnDesktop = false;

    private RectTransform area;
    private int pointerId = int.MinValue;

    /// <summary>Stick direction, screen up = +Y. Length 0..1.</summary>
    public Vector2 Value { get; private set; }
    public bool IsHeld => pointerId != int.MinValue;

    private void Awake()
    {
        area = (RectTransform)transform;

        bool touch = Application.isMobilePlatform || Input.touchSupported;
        if (!touch && !showOnDesktop)
        {
            gameObject.SetActive(false);
            return;
        }

        SetStickVisible(false);
    }

    private void OnDisable()
    {
        Release();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (IsHeld)
            return;

        pointerId = eventData.pointerId;

        if (background != null && ToLocal(eventData, out Vector2 local))
            background.anchoredPosition = local;

        SetStickVisible(true);
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != pointerId || background == null)
            return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, eventData.pressEventCamera, out Vector2 offset))
            return;

        Vector2 clamped = Vector2.ClampMagnitude(offset, radius);
        if (handle != null)
            handle.anchoredPosition = clamped;

        Vector2 v = clamped / radius;
        Value = v.magnitude < deadZone ? Vector2.zero : v;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId == pointerId)
            Release();
    }

    private void Release()
    {
        pointerId = int.MinValue;
        Value = Vector2.zero;
        if (handle != null)
            handle.anchoredPosition = Vector2.zero;
        SetStickVisible(false);
    }

    private bool ToLocal(PointerEventData eventData, out Vector2 local)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(area, eventData.position, eventData.pressEventCamera, out local);
    }

    private void SetStickVisible(bool visible)
    {
        if (background != null)
            background.gameObject.SetActive(visible);
    }
}
