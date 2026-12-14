using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Onboarding guide display: one short goal on a banner at the top of the
/// HUD and a small bobbing marker above the current goal in the world.
/// Display only; <see cref="MarketProgression"/> decides what to show.
///
/// Banner (optional, falls back to the plain label): when the goal text
/// changes it slides down and fades in with a small bounce, then breathes
/// gently; an empty goal fades it out.
/// </summary>
public class GuideView : MonoBehaviour
{
    [SerializeField] private Text goalLabel;

    [Header("Banner (optional)")]
    [Tooltip("Banner holding the label; animated in/out. Leave empty to show only the label.")]
    [SerializeField] private RectTransform banner;
    [SerializeField] private CanvasGroup bannerGroup;
    [SerializeField] private float enterDuration = 0.4f;
    [SerializeField] private float enterDrop = 60f;
    [SerializeField] private float exitDuration = 0.2f;
    [SerializeField] private float breatheAmount = 0.025f;
    [SerializeField] private float breatheSpeed = 2.2f;

    [Header("World marker")]
    [Tooltip("World marker shown above the goal (e.g. a gold diamond).")]
    [SerializeField] private Transform marker;
    [SerializeField] private float hoverHeight = 2.6f;
    [SerializeField] private float bobAmount = 0.2f;
    [SerializeField] private float bobSpeed = 3f;
    [SerializeField] private float spinSpeed = 90f;

    private Transform target;
    private Vector3 targetOffset;

    private Vector2 bannerRestPosition;
    private bool bannerRestKnown;
    private float animTime;
    private bool showing;

    public string CurrentText => goalLabel != null ? goalLabel.text : "";
    public Transform CurrentTarget => target;
    public bool BannerVisible => banner != null ? banner.gameObject.activeSelf && showing : goalLabel != null && goalLabel.gameObject.activeSelf;

    private void Awake()
    {
        RememberRest();
    }

    public void Show(string text, Transform goalTarget, Vector3 offset = default)
    {
        target = goalTarget;
        targetOffset = offset;

        bool hasText = !string.IsNullOrEmpty(text);
        bool changed = goalLabel != null && goalLabel.text != text;

        if (goalLabel != null && hasText)
            goalLabel.text = text;

        if (banner == null)
        {
            if (goalLabel != null)
                goalLabel.gameObject.SetActive(hasText);
        }
        else
        {
            RememberRest();
            if (hasText)
            {
                if (changed || !showing)
                {
                    banner.gameObject.SetActive(true);
                    showing = true;
                    animTime = 0f; // replay the entrance for every new goal
                }
            }
            else if (showing)
            {
                showing = false;
                animTime = 0f;
            }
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
        UpdateBanner();
    }

    private void RememberRest()
    {
        if (banner != null && !bannerRestKnown)
        {
            bannerRestPosition = banner.anchoredPosition;
            bannerRestKnown = true;
        }
    }

    private void UpdateBanner()
    {
        if (banner == null || !banner.gameObject.activeSelf)
            return;

        animTime += Time.unscaledDeltaTime;

        if (showing)
        {
            float t = Mathf.Clamp01(animTime / enterDuration);
            float slide = 1f - EaseOutBack(t);           // 1 → 0 (with a small overshoot)
            banner.anchoredPosition = bannerRestPosition + Vector2.up * (enterDrop * slide);
            if (bannerGroup != null) bannerGroup.alpha = Mathf.Clamp01(t * 2f);

            float breathe = t >= 1f ? 1f + Mathf.Sin((animTime - enterDuration) * breatheSpeed) * breatheAmount : 1f;
            banner.localScale = Vector3.one * breathe;
        }
        else
        {
            float t = Mathf.Clamp01(animTime / exitDuration);
            if (bannerGroup != null) bannerGroup.alpha = 1f - t;
            banner.anchoredPosition = bannerRestPosition + Vector2.up * (enterDrop * 0.5f * t);
            if (t >= 1f)
            {
                banner.gameObject.SetActive(false);
                banner.anchoredPosition = bannerRestPosition;
                banner.localScale = Vector3.one;
                if (goalLabel != null) goalLabel.text = "";
            }
        }
    }

    private void UpdateMarker()
    {
        if (marker == null || target == null)
            return;

        float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmount;
        marker.position = target.position + targetOffset + Vector3.up * (hoverHeight + bob);
        marker.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.6f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
