using UnityEngine;

/// <summary>
/// Keeps a transform facing the main camera (labels, status marks, name
/// tags). Turns with the camera only; it never moves the camera.
/// </summary>
public class Billboard : MonoBehaviour
{
    private void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam != null) transform.rotation = cam.transform.rotation;
    }
}
