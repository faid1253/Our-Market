using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Onboarding guide display: one short goal line on the HUD and a small
/// bobbing marker above the current goal in the world. Display only;
/// <see cref="MarketProgression"/> decides what to show.
/// </summary>
public class GuideView : MonoBehaviour
{
    [SerializeField] private Text goalLabel;
    [Tooltip("World marker shown above the goal (e.g. a gold diamond).")]
    [SerializeField] private Transform marker;
    [SerializeField] private float hoverHeight = 2.6f;
    [SerializeField] private float bobAmount = 0.2f;
    [SerializeField] private float bobSpeed = 3f;
    [SerializeField] private float spinSpeed = 90f;

    private Transform target;
    private Vector3 targetOffset;

    public string CurrentText => goalLabel != null ? goalLabel.text : "";
    public Transform CurrentTarget => target;

    public void Show(string text, Transform goalTarget, Vector3 offset = default)
    {
        target = goalTarget;
        targetOffset = offset;

        if (goalLabel != null)
        {
            goalLabel.text = text;
            goalLabel.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        if (marker != null)
            marker.gameObject.SetActive(target != null);

        UpdateMarker();
    }

    public void Hide()
    {
        Show("", null);
    }

    private void LateUpdate()
    {
        UpdateMarker();
    }

    private void UpdateMarker()
    {
        if (marker == null || target == null)
            return;

        float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmount;
        marker.position = target.position + targetOffset + Vector3.up * (hoverHeight + bob);
        marker.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
    }
}
