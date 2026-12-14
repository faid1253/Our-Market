using System;
using System.Collections.Generic;
using UnityEngine;

public enum HelperState
{
    Resting,
    GoingToField,
    Picking,
    GoingToShelf,
    Stocking,
    OnBreak,
    Waiting
}

/// <summary>
/// Optional stock assistant (expansion spec §10). Bounded helper, not
/// automation:
///   - Does one assigned job (or rests): pick ripe produce from the job's
///     fields and stock the job's shelf. The player picks the job in the
///     side panel; the default is to rest until asked.
///   - Uses the same atomic transfers as the player (field → own 3-item
///     stack → shelf); nothing teleports, nothing is created.
///   - Walks visibly along a small lane graph (nodes + links laid out over
///     open ground), always taking the shortest route between nodes.
///   - Takes a short break at home every few trips and says a few lines.
///   - Has no collider and no <see cref="PlayerCarryStack"/>, so it can never
///     trigger player-only pads, checkout or cash collection.
///   - Reserves the field it is heading to so other helpers (future) do not
///     claim the same produce.
/// PLACEHOLDER ART: primitive body built at start.
/// </summary>
public class HelperWorker : MonoBehaviour
{
    [Serializable]
    public class Job
    {
        public string jobId = "";
        public string displayName = "";
        public List<GardenBed> fields = new List<GardenBed>();
        [Tooltip("Lane node to stand on while picking each field (same order as fields).")]
        public List<int> fieldNodes = new List<int>();
        public DisplayShelf shelf;
        [Tooltip("Lane node to stand on while stocking the shelf.")]
        public int shelfNode;
    }

    [SerializeField] private string workerName = "Pip";
    [SerializeField] private string favoriteJobId = "tomatoes";
    [SerializeField] private List<Job> jobs = new List<Job>();
    [Tooltip("-1 = resting. Changed from the side panel.")]
    [SerializeField] private int assignedJob = -1;

    [Header("Ability")]
    [Min(1)] [SerializeField] private int carryCapacity = 3;
    [Min(0.5f)] [SerializeField] private float walkSpeed = 2.6f;
    [Min(0.05f)] [SerializeField] private float actionInterval = 0.35f;
    [Min(1)] [SerializeField] private int tripsBeforeBreak = 4;
    [Min(1f)] [SerializeField] private float breakSeconds = 6f;

    [Header("Lanes")]
    [SerializeField] private Transform[] nodes = new Transform[0];
    [Tooltip("Walkable straight links between node indices.")]
    [SerializeField] private Vector2Int[] links = new Vector2Int[0];
    [SerializeField] private int homeNode;
    [SerializeField] private Transform carryPoint;

    [Header("Personality")]
    [SerializeField] private string[] chatter = { "What a lovely day!", "These look tasty!", "Coming through!", "I love this market." };
    [SerializeField] private string[] breakLines = { "Tea break!", "Just a little rest...", "Ahh, sunshine." };
    [SerializeField] private string[] favoriteLines = { "My favourite job!", "Yay, tomatoes!" };

    private const float Arrive = 0.06f;

    private ItemContainer carried;
    private readonly ItemViewList carriedViews = new ItemViewList();
    private readonly Queue<Vector3> path = new Queue<Vector3>();
    private GardenBed targetField;
    private Job deliveringTo;
    private int currentNode;
    private float actionTimer;
    private float stateTimer;
    private float chatTimer;
    private float speechTimer;
    private TextMesh speech;
    private Transform body;

    public string WorkerName => workerName;
    public HelperState State { get; private set; } = HelperState.Resting;
    public int AssignedJob => assignedJob;
    public IReadOnlyList<Job> Jobs => jobs;
    public int Trips { get; private set; }
    public int TripsSinceBreak { get; private set; }
    public string Mood { get; private set; } = "Resting";
    public string LastLine { get; private set; } = "";
    public int CurrentNode => currentNode;
    public bool IsWalking => path.Count > 0;

    public ItemContainer Carried
    {
        get
        {
            if (carried == null)
            {
                carried = new ItemContainer(workerName + " carry", carryCapacity) { SingleItemType = true };
                carried.Changed += c => carriedViews.Sync(c.Items, carryPoint, StackPosition);
            }
            return carried;
        }
    }

    public string AssignedName => assignedJob >= 0 && assignedJob < jobs.Count ? jobs[assignedJob].displayName : "Resting";

    private void Awake()
    {
        _ = Carried;
        BuildLook();
    }

    private void OnEnable()
    {
        currentNode = Mathf.Clamp(homeNode, 0, Mathf.Max(0, nodes.Length - 1));
        if (nodes.Length > 0 && nodes[currentNode] != null)
            transform.position = Flat(nodes[currentNode].position);
        path.Clear();
        chatTimer = UnityEngine.Random.Range(6f, 12f);
    }

    private void OnDisable() => JobReservations.ReleaseAll(this);

    private void OnDestroy()
    {
        JobReservations.ReleaseAll(this);
        carriedViews.Clear();
    }

    /// <summary>Side panel: assign a job index, or -1 to rest. Carried goods are kept (never dropped).</summary>
    public void Assign(int jobIndex)
    {
        if (jobIndex < -1 || jobIndex >= jobs.Count || jobIndex == assignedJob) return;

        assignedJob = jobIndex;
        JobReservations.ReleaseAll(this);
        targetField = null;
        if (State == HelperState.Picking || State == HelperState.Stocking || State == HelperState.Resting || State == HelperState.Waiting)
            SetState(HelperState.Waiting);

        if (jobIndex >= 0 && jobs[jobIndex].jobId == favoriteJobId && favoriteLines.Length > 0)
            Say(favoriteLines[UnityEngine.Random.Range(0, favoriteLines.Length)]);
        else
            Say(jobIndex >= 0 ? "On it!" : "Break time? Yes please!");
    }

    /// <summary>Load path: restores assignment, trips and carried items once.</summary>
    public void RestoreSaved(int job, IList<ItemDefinition> items, int trips)
    {
        assignedJob = job >= -1 && job < jobs.Count ? job : -1;
        Trips = Mathf.Max(0, trips);
        foreach (ItemDefinition item in items)
            if (item != null && !ItemTransfer.TryProduce(Carried, item)) break;
    }

    public int JobIndex(string jobId) => jobs.FindIndex(j => j.jobId == jobId);

    // ---------------- behaviour ----------------

    private void Update()
    {
        stateTimer += Time.deltaTime;
        UpdateSpeech();

        if (path.Count > 0)
        {
            FollowPath();
            Animate(true);
            return;
        }
        Animate(false);

        Job job = assignedJob >= 0 && assignedJob < jobs.Count ? jobs[assignedJob] : null;

        switch (State)
        {
            case HelperState.GoingToField: SetState(HelperState.Picking); break;
            case HelperState.GoingToShelf: SetState(HelperState.Stocking); break;
            case HelperState.Picking: UpdatePicking(); break;
            case HelperState.Stocking: UpdateStocking(deliveringTo); break;
            case HelperState.OnBreak:
                Mood = "Relaxed";
                if (stateTimer >= breakSeconds) { TripsSinceBreak = 0; SetState(HelperState.Waiting); }
                break;
            case HelperState.Resting:
                if (job != null) SetState(HelperState.Waiting);
                break;
            default: Decide(job); break;
        }
    }

    private void Decide(Job job)
    {
        if (job == null)
        {
            Mood = "Resting";
            WalkTo(homeNode);
            SetState(HelperState.Resting);
            return;
        }

        if (TripsSinceBreak >= tripsBeforeBreak && Carried.IsEmpty)
        {
            WalkTo(homeNode);
            SetState(HelperState.OnBreak);
            if (breakLines.Length > 0) Say(breakLines[UnityEngine.Random.Range(0, breakLines.Length)]);
            return;
        }

        if (!Carried.IsEmpty)
        {
            // Goods from an earlier job go to whichever job's shelf takes them.
            Job deliver = AcceptsCarried(job) ? job : null;
            if (deliver == null)
                foreach (Job other in jobs)
                    if (AcceptsCarried(other)) { deliver = other; break; }

            if (deliver != null && !deliver.shelf.Stock.IsFull)
            {
                deliveringTo = deliver;
                WalkTo(deliver.shelfNode);
                SetState(HelperState.GoingToShelf);
            }
            else
            {
                Mood = deliver != null ? "Shelf is full" : "Puzzled";
                SetState(HelperState.Waiting); // never drops goods; waits for room
            }
            return;
        }

        // Fetch only when the shelf has room and something is ripe.
        if (job.shelf == null || !job.shelf.IsOpen || job.shelf.Stock.IsFull)
        {
            Mood = job.shelf != null && job.shelf.IsOpen ? "Shelf is full" : "Waiting for a shelf";
            SetState(HelperState.Waiting);
            return;
        }

        for (int i = 0; i < job.fields.Count; i++)
        {
            GardenBed f = job.fields[i];
            if (f == null || !f.isActiveAndEnabled || f.Plot == null || f.Plot.ReadyQuantity == 0) continue;
            if (!JobReservations.TryClaim(f, this)) continue;

            targetField = f;
            WalkTo(i < job.fieldNodes.Count ? job.fieldNodes[i] : currentNode);
            Mood = "Busy";
            SetState(HelperState.GoingToField);
            return;
        }

        Mood = "Waiting for ripe crops";
        SetState(HelperState.Waiting);
    }

    private bool AcceptsCarried(Job j) =>
        j != null && j.shelf != null && j.shelf.IsOpen && Carried.Top == j.shelf.AcceptedItem;

    private void UpdatePicking()
    {
        actionTimer -= Time.deltaTime;
        if (actionTimer > 0f) return;
        actionTimer = actionInterval;

        bool done = targetField == null || targetField.Plot == null || Carried.IsFull ||
                    !targetField.Plot.TryHarvestOne(Carried);
        if (done)
        {
            JobReservations.Release(targetField, this);
            targetField = null;
            SetState(HelperState.Waiting);
        }
    }

    private void UpdateStocking(Job job)
    {
        actionTimer -= Time.deltaTime;
        if (actionTimer > 0f) return;
        actionTimer = actionInterval;

        if (job != null && job.shelf != null && job.shelf.TryStockFrom(Carried))
            return;

        deliveringTo = null;
        if (Carried.IsEmpty)
        {
            Trips++;
            TripsSinceBreak++;
            Mood = "Proud";
        }
        else
        {
            Mood = "Shelf is full";
        }
        SetState(HelperState.Waiting);
    }

    // ---------------- lanes ----------------

    /// <summary>Queues the shortest lane route from the current node to <paramref name="target"/>.</summary>
    private void WalkTo(int target)
    {
        if (nodes.Length == 0 || target < 0 || target >= nodes.Length || target == currentNode)
            return;

        List<int> route = ShortestRoute(currentNode, target);
        if (route == null)
        {
            Debug.LogWarning(workerName + ": no lane route from node " + currentNode + " to " + target + ".", this);
            return;
        }

        path.Clear();
        for (int i = 1; i < route.Count; i++)
            if (nodes[route[i]] != null) path.Enqueue(Flat(nodes[route[i]].position));
        currentNode = target;
    }

    public List<int> ShortestRoute(int from, int to)
    {
        int n = nodes.Length;
        float[] dist = new float[n];
        int[] prev = new int[n];
        bool[] done = new bool[n];
        for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; prev[i] = -1; }
        dist[from] = 0f;

        for (int step = 0; step < n; step++)
        {
            int u = -1;
            for (int i = 0; i < n; i++)
                if (!done[i] && dist[i] < float.MaxValue && (u < 0 || dist[i] < dist[u])) u = i;
            if (u < 0) break;
            done[u] = true;
            if (u == to) break;

            foreach (Vector2Int l in links)
            {
                int v = l.x == u ? l.y : l.y == u ? l.x : -1;
                if (v < 0 || v >= n || done[v] || nodes[u] == null || nodes[v] == null) continue;
                float d = dist[u] + Vector3.Distance(nodes[u].position, nodes[v].position);
                if (d < dist[v]) { dist[v] = d; prev[v] = u; }
            }
        }

        if (dist[to] == float.MaxValue) return null;
        List<int> route = new List<int>();
        for (int at = to; at >= 0; at = prev[at]) route.Insert(0, at);
        return route;
    }

    private void FollowPath()
    {
        Vector3 target = path.Peek();
        Vector3 to = target - transform.position;
        to.y = 0f;
        if (to.magnitude <= Arrive)
        {
            transform.position = target;
            path.Dequeue();
            return;
        }
        transform.position = Vector3.MoveTowards(transform.position, target, walkSpeed * Time.deltaTime);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to.normalized), 540f * Time.deltaTime);
    }

    private static Vector3 Flat(Vector3 p) => new Vector3(p.x, 0f, p.z);

    private void SetState(HelperState next)
    {
        State = next;
        stateTimer = 0f;
        actionTimer = actionInterval;
    }

    // ---------------- personality ----------------

    private void UpdateSpeech()
    {
        if (speechTimer > 0f)
        {
            speechTimer -= Time.deltaTime;
            if (speechTimer <= 0f && speech != null) speech.text = workerName;
        }

        chatTimer -= Time.deltaTime;
        if (chatTimer <= 0f)
        {
            chatTimer = UnityEngine.Random.Range(10f, 18f);
            if (chatter.Length > 0 && State != HelperState.Resting)
                Say(chatter[UnityEngine.Random.Range(0, chatter.Length)]);
        }
    }

    private void Say(string line)
    {
        LastLine = line;
        if (speech != null) speech.text = workerName + ": " + line;
        speechTimer = 2.8f;
    }

    private void Animate(bool walking)
    {
        if (body == null) return;
        float bob = walking ? Mathf.Abs(Mathf.Sin(Time.time * 11f)) * 0.06f : Mathf.Sin(Time.time * 2f) * 0.01f;
        body.localPosition = new Vector3(0f, bob, 0f);
    }

    private Vector3 StackPosition(int index)
    {
        float y = 0f;
        for (int i = 0; i < index; i++) y += Carried.Items[i].StackHeight;
        return new Vector3(0f, y, 0f);
    }

    private void BuildLook()
    {
        body = new GameObject("Body").transform;
        body.SetParent(transform, false);

        Part(PrimitiveType.Capsule, body, new Vector3(0f, 0.75f, 0f), new Vector3(0.6f, 0.6f, 0.6f), new Color(0.98f, 0.82f, 0.62f));   // body
        Part(PrimitiveType.Cube, body, new Vector3(0f, 0.6f, 0.2f), new Vector3(0.5f, 0.55f, 0.12f), new Color(0.35f, 0.62f, 0.35f));  // apron
        Part(PrimitiveType.Sphere, body, new Vector3(0f, 1.45f, 0f), Vector3.one * 0.45f, new Color(0.99f, 0.86f, 0.70f));              // head
        Part(PrimitiveType.Cylinder, body, new Vector3(0f, 1.72f, 0f), new Vector3(0.6f, 0.04f, 0.6f), new Color(0.92f, 0.78f, 0.35f));  // hat brim
        Part(PrimitiveType.Cylinder, body, new Vector3(0f, 1.82f, 0f), new Vector3(0.32f, 0.1f, 0.32f), new Color(0.92f, 0.78f, 0.35f)); // hat top
        Part(PrimitiveType.Sphere, body, new Vector3(-0.09f, 1.5f, 0.2f), Vector3.one * 0.06f, new Color(0.1f, 0.08f, 0.06f));
        Part(PrimitiveType.Sphere, body, new Vector3(0.09f, 1.5f, 0.2f), Vector3.one * 0.06f, new Color(0.1f, 0.08f, 0.06f));

        if (carryPoint == null)
        {
            carryPoint = new GameObject("CarryPoint").transform;
            carryPoint.SetParent(transform, false);
            carryPoint.localPosition = new Vector3(0f, 2.05f, 0f);
        }

        GameObject tag = new GameObject("NameTag");
        tag.transform.SetParent(transform, false);
        tag.transform.localPosition = new Vector3(0f, 3.1f, 0f);
        speech = tag.AddComponent<TextMesh>();
        Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        speech.font = font;
        tag.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        speech.text = workerName;
        speech.fontSize = 48;
        speech.characterSize = 0.05f;
        speech.anchor = TextAnchor.MiddleCenter;
        speech.alignment = TextAlignment.Center;
        speech.color = new Color(0.25f, 0.15f, 0.06f);
        tag.AddComponent<Billboard>();
    }

    private static Material sharedLit;

    // Domain Reload is disabled: drop the runtime material at every Play start.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => sharedLit = null;

    private static void Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        UnityEngine.Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Renderer r = go.GetComponent<Renderer>();
        if (sharedLit == null)
        {
            sharedLit = new Material(Shader.Find("Standard")) { name = "HelperPart (runtime)" };
            sharedLit.SetFloat("_Glossiness", 0.1f);
        }
        r.sharedMaterial = sharedLit;
        MaterialPropertyBlock b = new MaterialPropertyBlock();
        b.SetColor("_Color", color);
        r.SetPropertyBlock(b);
    }
}

/// <summary>
/// Who is working on what (expansion spec §10.1): a helper claims a field
/// before walking to it so two helpers never chase the same produce.
/// Transfers are atomic anyway; this only prevents wasted trips.
/// </summary>
public static class JobReservations
{
    private static readonly Dictionary<object, object> claims = new Dictionary<object, object>();

    // Domain Reload is disabled: start every Play session with no claims.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => claims.Clear();

    public static bool TryClaim(object target, object owner)
    {
        if (target == null) return false;
        object current;
        if (claims.TryGetValue(target, out current) && current != null && !current.Equals(owner))
        {
            UnityEngine.Object u = current as UnityEngine.Object;
            if (!(current is UnityEngine.Object) || u != null)
                return false; // claimed by a live owner
        }
        claims[target] = owner;
        return true;
    }

    public static void Release(object target, object owner)
    {
        object current;
        if (target != null && claims.TryGetValue(target, out current) && Equals(current, owner))
            claims.Remove(target);
    }

    public static void ReleaseAll(object owner)
    {
        List<object> mine = new List<object>();
        foreach (KeyValuePair<object, object> kv in claims)
            if (Equals(kv.Value, owner)) mine.Add(kv.Key);
        foreach (object k in mine) claims.Remove(k);
    }

    public static bool IsClaimed(object target) => target != null && claims.ContainsKey(target);
}
