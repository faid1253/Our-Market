using UnityEngine;

/// <summary>
/// Short-lived world text ("+$5") that rises, faces the camera and fades.
/// Pure feedback: nothing reads it.
/// </summary>
public class FloatingText : MonoBehaviour
{
    private TextMesh text;
    private float age;
    private float lifetime;
    private float riseSpeed;
    private Color baseColor;

    public static FloatingText Spawn(Vector3 position, string message, Color color,
        float lifetime = 1f, float riseSpeed = 1.2f, float characterSize = 0.12f)
    {
        var go = new GameObject("FloatingText");
        go.transform.position = position;

        var mesh = go.AddComponent<TextMesh>();
        mesh.text = message;
        mesh.color = color;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.fontSize = 64;
        mesh.characterSize = characterSize;
        mesh.fontStyle = FontStyle.Bold;

        Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (font != null)
        {
            mesh.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        var floating = go.AddComponent<FloatingText>();
        floating.text = mesh;
        floating.lifetime = Mathf.Max(0.1f, lifetime);
        floating.riseSpeed = riseSpeed;
        floating.baseColor = color;
        floating.FaceCamera();
        return floating;
    }

    private void Update()
    {
        age += Time.deltaTime;
        transform.position += Vector3.up * riseSpeed * Time.deltaTime;
        FaceCamera();

        float t = age / lifetime;
        Color c = baseColor;
        c.a = 1f - Mathf.Clamp01((t - 0.5f) * 2f);
        text.color = c;

        if (age >= lifetime)
            Destroy(gameObject);
    }

    private void FaceCamera()
    {
        Camera cam = Camera.main;
        if (cam != null)
            transform.rotation = cam.transform.rotation;
    }
}
