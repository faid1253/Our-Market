using UnityEngine;

/// <summary>
/// Small in-world status readout (expansion spec §12): a line of text and an
/// optional progress bar floating above a machine, pen or field, always
/// facing the fixed camera. Stations call <see cref="Set"/>; it only touches
/// the TextMesh when the text actually changes.
/// </summary>
public class StationIndicator : MonoBehaviour
{
    [SerializeField] private TextMesh label;
    [Tooltip("Scaled along local X from 0 to 1. Its parent is hidden when no progress is shown.")]
    [SerializeField] private Transform fill;
    [SerializeField] private GameObject barRoot;
    [SerializeField] private float bobAmount = 0.05f;

    private string current;
    private Vector3 basePosition;
    private bool hasBase;

    public string Text => current ?? "";

    /// <param name="progress">0..1 to show the bar, negative to hide it.</param>
    public void Set(string text, float progress = -1f, Color? color = null)
    {
        if (label != null && text != current)
        {
            current = text;
            label.text = text;
        }

        if (label != null && color.HasValue)
            label.color = color.Value;

        bool showBar = progress >= 0f;
        if (barRoot != null && barRoot.activeSelf != showBar)
            barRoot.SetActive(showBar);

        if (showBar && fill != null)
        {
            Vector3 s = fill.localScale;
            s.x = Mathf.Max(0.0001f, Mathf.Clamp01(progress));
            fill.localScale = s;
        }
    }

    private void LateUpdate()
    {
        if (!hasBase)
        {
            basePosition = transform.localPosition;
            hasBase = true;
        }

        Camera cam = Camera.main;
        if (cam != null)
            transform.rotation = cam.transform.rotation;

        transform.localPosition = basePosition + Vector3.up * (Mathf.Sin(Time.time * 2f) * bobAmount);
    }
}
