using UnityEngine;

/// <summary>
/// Fits this RectTransform to <see cref="Screen.safeArea"/> (notches, home
/// indicator, rounded corners). Put gameplay HUD elements under it.
/// Re-applies when the screen size, orientation or safe area changes.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    private RectTransform rect;
    private Rect applied;
    private Vector2Int appliedScreen;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        Apply();
    }

    private void Update()
    {
        if (Screen.safeArea != applied || appliedScreen.x != Screen.width || appliedScreen.y != Screen.height)
            Apply();
    }

    private void Apply()
    {
        Rect safe = Screen.safeArea;
        applied = safe;
        appliedScreen = new Vector2Int(Screen.width, Screen.height);

        if (Screen.width <= 0 || Screen.height <= 0)
            return;

        Vector2 min = safe.position;
        Vector2 max = safe.position + safe.size;
        min.x /= Screen.width; max.x /= Screen.width;
        min.y /= Screen.height; max.y /= Screen.height;

        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
