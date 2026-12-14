using UnityEngine;

/// <summary>
/// Visual-only animal (expansion spec §6.1): builds a cute primitive body
/// and wanders inside its pen. Its mood follows the pen's real state:
///   producing, first eatSeconds → walks to the trough and eats (head bob)
///   producing afterwards        → wanders / pecks / grazes
///   no feed                     → waits by the trough, "!" above its head
///   tray full                   → rests (sits down)
/// It never changes feed, products or timers.
/// PLACEHOLDER ART: replace the primitive body with modelled animals later.
/// </summary>
public class AnimalAgent : MonoBehaviour
{
    private AnimalPen pen;
    private int index;
    private Transform body;
    private Transform head;
    private GameObject hungryMark;
    private Vector3 target;
    private float retargetTimer;
    private float pauseTimer;
    private float sitAmount;
    private float bodyBaseY;
    private float headBaseY;

    public void Init(AnimalPen owner, int animalIndex)
    {
        pen = owner;
        index = animalIndex;
        Build(owner.Species.Look, owner.Species.BodyScale);
        target = owner.RandomPointInside(0.4f);
    }

    private void Update()
    {
        if (pen == null || pen.Species == null) return;

        AnimalDefinition s = pen.Species;
        float cycle = pen.CycleOf(index);
        bool eating = cycle >= 0f && cycle < s.EatSeconds;
        bool hungry = cycle < 0f && !pen.HasFeed;
        bool resting = cycle < 0f && pen.HasFeed; // waiting for tray room

        if (hungryMark != null && hungryMark.activeSelf != hungry)
            hungryMark.SetActive(hungry);

        Vector3 goal;
        if (eating || hungry)
        {
            goal = pen.ClampInside(pen.EatPosition + new Vector3((index % 3 - 1) * 0.45f, 0f, 0f), 0.2f);
        }
        else
        {
            retargetTimer -= Time.deltaTime;
            if (retargetTimer <= 0f || (target - transform.position).sqrMagnitude < 0.01f)
            {
                target = pen.RandomPointInside(0.4f);
                retargetTimer = Random.Range(3f, 6f);
                pauseTimer = Random.Range(0.5f, 2f);
            }
            goal = target;
        }

        float speed = s.WalkSpeed * (resting ? 0f : 1f);
        if (pauseTimer > 0f && !eating && !hungry) { pauseTimer -= Time.deltaTime; speed = 0f; }

        Vector3 to = goal - transform.position;
        to.y = 0f;
        bool moving = to.magnitude > 0.05f && speed > 0f;
        if (moving)
        {
            Vector3 step = Vector3.ClampMagnitude(to, speed * Time.deltaTime);
            transform.position = pen.ClampInside(transform.position + step, 0.15f);
            Quaternion look = Quaternion.LookRotation(to.normalized);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 360f * Time.deltaTime);
        }

        // Body language.
        sitAmount = Mathf.MoveTowards(sitAmount, resting ? 1f : 0f, Time.deltaTime * 2f);
        float hop = moving ? Mathf.Abs(Mathf.Sin(Time.time * 10f + index)) * 0.04f : 0f;
        body.localPosition = new Vector3(0f, bodyBaseY * (1f - 0.35f * sitAmount) + hop, 0f);

        float peck = (eating || (!moving && !resting)) ? Mathf.Max(0f, Mathf.Sin(Time.time * (eating ? 9f : 3f) + index)) : 0f;
        head.localPosition = new Vector3(head.localPosition.x, headBaseY * (1f - 0.3f * sitAmount) - peck * 0.08f * pen.Species.BodyScale, head.localPosition.z);
    }

    // ---------- primitive art ----------

    private void Build(AnimalLook look, float scale)
    {
        if (look == AnimalLook.Chicken)
        {
            body = Part(PrimitiveType.Sphere, "Body", transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.34f, 0.3f, 0.42f) * scale, new Color(0.98f, 0.97f, 0.93f));
            head = Part(PrimitiveType.Sphere, "Head", transform, new Vector3(0f, 0.45f, 0.16f) * scale, Vector3.one * 0.2f * scale, new Color(0.98f, 0.97f, 0.93f));
            Part(PrimitiveType.Cube, "Beak", head, new Vector3(0f, -0.05f, 0.55f), new Vector3(0.35f, 0.25f, 0.45f), new Color(1f, 0.7f, 0.15f));
            Part(PrimitiveType.Sphere, "Comb", head, new Vector3(0f, 0.5f, 0.1f), new Vector3(0.2f, 0.45f, 0.5f), new Color(0.9f, 0.15f, 0.15f));
            Part(PrimitiveType.Sphere, "EyeL", head, new Vector3(-0.42f, 0.1f, 0.25f), Vector3.one * 0.18f, new Color(0.1f, 0.08f, 0.06f));
            Part(PrimitiveType.Sphere, "EyeR", head, new Vector3(0.42f, 0.1f, 0.25f), Vector3.one * 0.18f, new Color(0.1f, 0.08f, 0.06f));
            Part(PrimitiveType.Sphere, "Tail", body, new Vector3(0f, 0.35f, -0.45f), new Vector3(0.6f, 0.7f, 0.35f), new Color(0.95f, 0.93f, 0.88f));
        }
        else
        {
            Color white = new Color(0.97f, 0.96f, 0.93f), black = new Color(0.16f, 0.14f, 0.13f), pink = new Color(0.98f, 0.72f, 0.72f);
            body = Part(PrimitiveType.Cube, "Body", transform, new Vector3(0f, 0.75f, 0f) * scale, new Vector3(0.75f, 0.6f, 1.35f) * scale, white);
            Part(PrimitiveType.Sphere, "Spot1", body, new Vector3(0.35f, 0.2f, 0.15f), new Vector3(0.35f, 0.5f, 0.35f), black);
            Part(PrimitiveType.Sphere, "Spot2", body, new Vector3(-0.38f, 0.05f, -0.2f), new Vector3(0.3f, 0.6f, 0.3f), black);
            head = Part(PrimitiveType.Cube, "Head", transform, new Vector3(0f, 1.05f, 0.78f) * scale, new Vector3(0.48f, 0.45f, 0.45f) * scale, white);
            Part(PrimitiveType.Cube, "Muzzle", head, new Vector3(0f, -0.25f, 0.5f), new Vector3(0.9f, 0.5f, 0.35f), pink);
            Part(PrimitiveType.Sphere, "EyeL", head, new Vector3(-0.3f, 0.15f, 0.5f), Vector3.one * 0.15f, black);
            Part(PrimitiveType.Sphere, "EyeR", head, new Vector3(0.3f, 0.15f, 0.5f), Vector3.one * 0.15f, black);
            Part(PrimitiveType.Cube, "HornL", head, new Vector3(-0.38f, 0.6f, 0f), new Vector3(0.12f, 0.3f, 0.12f), new Color(0.95f, 0.88f, 0.7f));
            Part(PrimitiveType.Cube, "HornR", head, new Vector3(0.38f, 0.6f, 0f), new Vector3(0.12f, 0.3f, 0.12f), new Color(0.95f, 0.88f, 0.7f));
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -0.26f : 0.26f, z = i < 2 ? 0.45f : -0.45f;
                Part(PrimitiveType.Cube, "Leg" + i, transform, new Vector3(x, 0.22f, z) * scale, new Vector3(0.16f, 0.45f, 0.16f) * scale, white);
            }
            Part(PrimitiveType.Sphere, "Udder", body, new Vector3(0f, -0.55f, -0.2f), new Vector3(0.35f, 0.25f, 0.3f), pink);
        }

        bodyBaseY = body.localPosition.y;
        headBaseY = head.localPosition.y;

        // "!" shown while hungry.
        GameObject mark = new GameObject("HungryMark");
        mark.transform.SetParent(transform, false);
        mark.transform.localPosition = new Vector3(0f, (look == AnimalLook.Cow ? 1.75f : 0.85f) * scale, 0f);
        TextMesh tm = mark.AddComponent<TextMesh>();
        Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        tm.font = font;
        mark.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        tm.text = "!";
        tm.fontSize = 64;
        tm.characterSize = 0.06f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = new Color(0.9f, 0.2f, 0.1f);
        tm.fontStyle = FontStyle.Bold;
        mark.AddComponent<Billboard>();
        hungryMark = mark;
        mark.SetActive(false);
    }

    private static Material sharedLit;

    // Domain Reload is disabled: drop the runtime material at every Play start.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => sharedLit = null;

    private static Transform Part(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;

        Renderer r = go.GetComponent<Renderer>();
        if (sharedLit == null)
        {
            Shader sh = Shader.Find("Standard");
            sharedLit = new Material(sh) { name = "AnimalPart (runtime)" };
            sharedLit.SetFloat("_Glossiness", 0.15f);
        }
        r.sharedMaterial = sharedLit;
        MaterialPropertyBlock b = new MaterialPropertyBlock();
        b.SetColor("_Color", color);
        r.SetPropertyBlock(b);
        return go.transform;
    }
}
