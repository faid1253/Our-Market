using UnityEngine;

/// <summary>
/// Short visual motion for a freshly spawned item view (added by
/// <see cref="ItemViewList"/>). Either flies in an arc from where the item
/// was taken (a transfer) or pops in with a small overshoot (new produce).
/// Ends exactly at the view's slot and removes itself. Purely cosmetic.
/// </summary>
public class ItemViewMotion : MonoBehaviour
{
    private const float FlyDuration = 0.28f;
    private const float PopDuration = 0.2f;
    private const float ArcHeight = 0.8f;

    private Vector3 targetLocal;
    private Vector3 fromWorld;
    private Vector3 baseScale;
    private bool flying;
    private float age;

    public static void Begin(GameObject view, Vector3 targetLocal, Vector3? fromWorld)
    {
        ItemViewMotion m = view.AddComponent<ItemViewMotion>();
        m.targetLocal = targetLocal;
        m.baseScale = view.transform.localScale;
        m.flying = fromWorld.HasValue;
        m.fromWorld = fromWorld ?? view.transform.position;
        m.Apply(0f);
    }

    private void Update()
    {
        age += Time.deltaTime;
        float duration = flying ? FlyDuration : PopDuration;
        float t = Mathf.Clamp01(age / duration);
        Apply(t);

        if (t >= 1f)
            Destroy(this);
    }

    private void Apply(float t)
    {
        Transform tr = transform;

        if (flying)
        {
            float e = 1f - (1f - t) * (1f - t); // ease out
            Vector3 to = tr.parent != null ? tr.parent.TransformPoint(targetLocal) : targetLocal;
            tr.position = Vector3.Lerp(fromWorld, to, e) + Vector3.up * (ArcHeight * Mathf.Sin(Mathf.PI * t));
            tr.localScale = baseScale;
            if (t >= 1f) tr.localPosition = targetLocal;
        }
        else
        {
            tr.localPosition = targetLocal;
            // 0 → 1.15 → 1
            float s = t < 0.7f ? Mathf.Lerp(0f, 1.15f, t / 0.7f) : Mathf.Lerp(1.15f, 1f, (t - 0.7f) / 0.3f);
            tr.localScale = baseScale * s;
        }
    }
}
