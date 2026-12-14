using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Saves and restores the single-player market (spec §14, tasks Phase 7).
///
/// - File: persistentDataPath/fileName, JSON (<see cref="SaveData"/>),
///   written to a temp file first and then swapped in, so a crash mid-write
///   cannot leave a half-written save.
/// - Saves every autosaveInterval seconds, on app pause and on quit.
/// - Loads once at Start (this runs after every other Start, see
///   DefaultExecutionOrder): missing file → new game; unreadable or newer
///   version → the file is kept as *.bad-&lt;time&gt; and a new game starts.
/// - Restores state through each system's own restore method, so visuals
///   are rebuilt from data exactly once.
/// - Customers are not saved: items a customer took but has not paid for
///   go back to the shelf in the save (no loss, no duplication). Paid cash
///   still on the counter is saved.
/// - Expansion (version 2): machines, animal pens and the helper are saved
///   by stable ID. After loading, time spent away (capped by
///   maxOfflineSeconds) is simulated in small steps through the same rules
///   as live play, so crops, machines and animals only produce what their
///   inputs, feed and tray space allow.
/// </summary>
[DefaultExecutionOrder(1000)]
public class SaveService : MonoBehaviour
{
    [SerializeField] private string fileName = "ourmarket_save.json";
    [SerializeField] private bool loadOnStart = true;
    [SerializeField] private bool saveEnabled = true;
    [Min(1f)] [SerializeField] private float autosaveInterval = 5f;

    [Header("State owners")]
    [SerializeField] private MarketEconomy economy;
    [SerializeField] private MarketProgression progression;
    [SerializeField] private PlayerCarryStack player;
    [SerializeField] private CashPile cashPile;
    [SerializeField] private List<ConstructionZone> constructions = new List<ConstructionZone>();
    [SerializeField] private List<UpgradeZone> upgrades = new List<UpgradeZone>();
    [SerializeField] private List<GardenBed> gardens = new List<GardenBed>();
    [SerializeField] private List<DisplayShelf> shelves = new List<DisplayShelf>();
    [SerializeField] private List<ProcessingStation> stations = new List<ProcessingStation>();
    [SerializeField] private List<AnimalPen> pens = new List<AnimalPen>();
    [SerializeField] private HelperWorker helper;
    [SerializeField] private ExpansionProgression expansion;

    [Header("Time away")]
    [SerializeField] private bool simulateTimeAway = true;
    [Tooltip("Most seconds of time away that are simulated on load.")]
    [Min(0f)] [SerializeField] private float maxOfflineSeconds = 1800f;
    [Min(0.1f)] [SerializeField] private float offlineStep = 1f;

    [Tooltip("Every item that can be saved, looked up by ItemDefinition.ItemId.")]
    [SerializeField] private List<ItemDefinition> itemCatalog = new List<ItemDefinition>();

    private float autosaveTimer;
    private bool loadFinished;
    private bool suppressSaving;

    public string SavePath => Path.Combine(Application.persistentDataPath, fileName);
    public string LastLoadResult { get; private set; } = "not loaded";
    public int SaveCount { get; private set; }
    public float LastOfflineSeconds { get; private set; }

    private void Start()
    {
        if (loadOnStart)
            Load();
        else
            LastLoadResult = "load disabled";

        loadFinished = true;
        autosaveTimer = autosaveInterval;
    }

    private void Update()
    {
        if (!loadFinished)
            return;

        autosaveTimer -= Time.unscaledDeltaTime;
        if (autosaveTimer <= 0f)
        {
            autosaveTimer = autosaveInterval;
            Save();
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) Save();
    }

    private void OnApplicationQuit() => Save();

    // ---------------- save ----------------

    public bool Save()
    {
        if (!saveEnabled || suppressSaving || !loadFinished)
            return false;

        try
        {
            string json = JsonUtility.ToJson(Capture(), true);
            string path = SavePath;
            string temp = path + ".tmp";
            File.WriteAllText(temp, json);
            File.Copy(temp, path, true);
            File.Delete(temp);
            SaveCount++;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Save failed: " + e.Message, this);
            return false;
        }
    }

    public SaveData Capture()
    {
        SaveData data = new SaveData();
        data.savedAtUtc = DateTime.UtcNow.ToString("o");

        if (economy != null) data.money = economy.Wallet.Money;
        if (cashPile != null) data.cashOnCounter = cashPile.Amount;
        if (progression != null) data.onboardingStep = progression.Step.ToString();

        foreach (ConstructionZone zone in constructions)
        {
            if (zone == null || zone.Project == null) continue; // never shown: nothing to keep
            data.projects.Add(new ProjectSave { id = zone.ProjectId, paid = zone.Project.Paid, state = zone.Project.State.ToString() });
        }

        foreach (UpgradeZone zone in upgrades)
        {
            if (zone == null || zone.Definition == null) continue;
            int paid = zone.CurrentProject != null ? zone.CurrentProject.Paid : 0;
            if (zone.Level == 0 && paid == 0) continue;
            data.upgrades.Add(new UpgradeSave { id = zone.Definition.UpgradeId, level = zone.Level, paid = paid });
        }

        foreach (GardenBed bed in gardens)
        {
            if (bed == null || bed.Plot == null) continue; // not built yet
            CropPlot plot = bed.Plot;
            data.gardens.Add(new GardenSave
            {
                id = bed.GardenId,
                state = plot.State.ToString(),
                growthElapsed = plot.GrowthElapsed,
                ready = plot.ReadyQuantity,
                regrowing = plot.RegrowTimersSnapshot(),
                yieldBonus = plot.YieldBonus
            });
        }

        // Items held by customers who have not paid go back to their shelf.
        Dictionary<DisplayShelf, int> returned = UnpaidCustomerItems();

        foreach (DisplayShelf shelf in shelves)
        {
            if (shelf == null) continue;
            StackSave s = new StackSave { id = shelf.ShelfId };
            AddItems(s, shelf.Stock);

            int back;
            if (returned.TryGetValue(shelf, out back) && shelf.AcceptedItem != null)
                for (int i = 0; i < back && s.items.Count < shelf.Stock.Capacity; i++)
                    s.items.Add(shelf.AcceptedItem.ItemId);

            data.shelves.Add(s);
        }

        foreach (ProcessingStation st in stations)
        {
            if (st == null || !st.gameObject.activeInHierarchy) continue; // not built yet
            StationSave ss = new StationSave
            {
                id = st.StationId,
                selectedRecipe = st.SelectedRecipe != null ? st.SelectedRecipe.RecipeId : "",
                activeRecipe = st.ActiveRecipe != null ? st.ActiveRecipe.RecipeId : "",
                progress = st.ProgressSeconds
            };
            AddIds(ss.input, st.Input);
            AddIds(ss.output, st.Output);
            data.stations.Add(ss);
        }

        foreach (AnimalPen pen in pens)
        {
            if (pen == null || !pen.gameObject.activeInHierarchy) continue;
            PenSave ps = new PenSave { id = pen.PenId, feedPortions = pen.FeedPortions, cycles = pen.CycleSnapshot() };
            AddIds(ps.trough, pen.Trough);
            AddIds(ps.output, pen.Output);
            data.pens.Add(ps);
        }

        if (helper != null && helper.gameObject.activeInHierarchy)
        {
            data.helper.present = true;
            data.helper.job = helper.AssignedJob >= 0 ? helper.Jobs[helper.AssignedJob].jobId : "";
            data.helper.trips = helper.Trips;
            AddIds(data.helper.carried, helper.Carried);
        }

        if (player != null)
        {
            data.carried.id = "player";
            AddItems(data.carried, player.Carried);
            data.hasPlayerPosition = true;
            data.playerPosition = player.transform.position;
        }

        return data;
    }

    private static void AddItems(StackSave save, ItemContainer container) => AddIds(save.items, container);

    private static void AddIds(List<string> ids, ItemContainer container)
    {
        for (int i = 0; i < container.Items.Count; i++)
            if (container.Items[i] != null)
                ids.Add(container.Items[i].ItemId);
    }

    private static Dictionary<DisplayShelf, int> UnpaidCustomerItems()
    {
        Dictionary<DisplayShelf, int> result = new Dictionary<DisplayShelf, int>();
        foreach (CustomerController c in FindObjectsOfType<CustomerController>())
        {
            if (c.Held == null || c.Held.Count == 0 || c.State >= CustomerState.Exit || c.Shelf == null)
                continue;

            int n;
            result.TryGetValue(c.Shelf, out n);
            result[c.Shelf] = n + c.Held.Count;
        }
        return result;
    }

    // ---------------- load ----------------

    private void Load()
    {
        string path = SavePath;
        if (!File.Exists(path))
        {
            LastLoadResult = "no save: new game";
            return;
        }

        SaveData data;
        try
        {
            data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            if (data == null) throw new Exception("empty file");
        }
        catch (Exception e)
        {
            KeepBadFile(path, "unreadable (" + e.Message + ")");
            return;
        }

        if (data.version < SaveData.OldestSupportedVersion || data.version > SaveData.CurrentVersion)
        {
            KeepBadFile(path, "unsupported version " + data.version);
            return;
        }

        try
        {
            Apply(data);
            LastLoadResult = "loaded v" + data.version + " saved " + data.savedAtUtc;
        }
        catch (Exception e)
        {
            // State may be half applied; restart clean rather than play on it.
            Debug.LogError("Save could not be applied: " + e, this);
            KeepBadFile(path, "apply failed (" + e.Message + ")");
            suppressSaving = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    private void KeepBadFile(string path, string reason)
    {
        string bad = path + ".bad-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        try { File.Move(path, bad); } catch (Exception) { }
        LastLoadResult = "save " + reason + ": kept as " + Path.GetFileName(bad) + ", new game";
        Debug.LogWarning("Save " + reason + ". Starting a new game; old file kept at " + bad, this);
    }

    private void Apply(SaveData data)
    {
        // 1. Onboarding first: it shows the pads (their Awake creates the projects).
        OnboardingStep step;
        if (progression != null && TryParse(data.onboardingStep, out step))
            progression.RestoreStep(step);

        // 2. Buildings (a built garden/shelf/counter becomes active here).
        foreach (ProjectSave p in data.projects)
        {
            ConstructionZone zone = constructions.Find(z => z != null && z.ProjectId == p.id);
            ConstructionState state;
            if (zone != null && TryParse(p.state, out state))
                zone.RestoreSaved(p.paid, state);
        }

        // 2b. Expansion pads: show every pad whose requirements are now
        // built, in dependency order, so built fields / machines / pens exist.
        if (expansion != null) expansion.ResolveNow();

        // 3. Gardens (needs their bed built).
        foreach (GardenSave g in data.gardens)
        {
            GardenBed bed = gardens.Find(b => b != null && b.GardenId == g.id);
            CropState state;
            if (bed != null && bed.Plot != null && TryParse(g.state, out state))
                bed.Plot.Restore(state, g.growthElapsed, g.ready, g.regrowing, g.yieldBonus);
        }

        // 4. Upgrades (carry capacity before carried items).
        foreach (UpgradeSave u in data.upgrades)
        {
            UpgradeZone zone = upgrades.Find(z => z != null && z.Definition != null && z.Definition.UpgradeId == u.id);
            if (zone != null)
                zone.RestoreSaved(u.level, u.paid);
        }

        // 5. Money and the cash waiting on the counter.
        if (economy != null) economy.Wallet.Restore(data.money);
        if (cashPile != null) cashPile.Restore(data.cashOnCounter);

        // 5b. Machines, animals and the helper (all built by now).
        foreach (StationSave ss in data.stations)
        {
            ProcessingStation st = stations.Find(x => x != null && x.StationId == ss.id);
            if (st == null || !st.gameObject.activeInHierarchy) continue;
            int sel = 0;
            for (int i = 0; i < st.Recipes.Count; i++)
                if (st.Recipes[i] != null && st.Recipes[i].RecipeId == ss.selectedRecipe) sel = i;
            st.RestoreSaved(sel, Items(ss.input), Items(ss.output), st.FindRecipe(ss.activeRecipe), ss.progress);
        }

        foreach (PenSave ps in data.pens)
        {
            AnimalPen pen = pens.Find(x => x != null && x.PenId == ps.id);
            if (pen == null || !pen.gameObject.activeInHierarchy) continue;
            pen.RestoreSaved(Items(ps.trough), ps.feedPortions, ps.cycles, Items(ps.output));
        }

        if (helper != null && data.helper != null && data.helper.present && helper.gameObject.activeInHierarchy)
            helper.RestoreSaved(helper.JobIndex(data.helper.job), Items(data.helper.carried), data.helper.trips);

        // 6. Items: re-created once on the fresh, empty containers.
        foreach (StackSave s in data.shelves)
        {
            DisplayShelf shelf = shelves.Find(x => x != null && x.ShelfId == s.id);
            if (shelf != null) RestoreItems(s, shelf.Stock);
        }

        if (player != null && data.carried != null)
        {
            RestoreItems(data.carried, player.Carried);

            if (data.hasPlayerPosition)
            {
                CharacterController cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = data.playerPosition;
                if (cc != null) cc.enabled = true;

                CameraFollow cam = FindObjectOfType<CameraFollow>();
                if (cam != null) cam.SnapToTarget();
            }
        }

        // 7. Time away, through the live rules (bounded by inputs, feed and space).
        SimulateTimeAway(data.savedAtUtc);

        // 8. Nothing already on screen is announced as new.
        if (expansion != null) expansion.MarkCurrentAsSeen();
    }

    private void SimulateTimeAway(string savedAtUtc)
    {
        LastOfflineSeconds = 0f;
        DateTime saved;
        if (!simulateTimeAway || string.IsNullOrEmpty(savedAtUtc) ||
            !DateTime.TryParse(savedAtUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out saved))
            return;

        double away = (DateTime.UtcNow - saved.ToUniversalTime()).TotalSeconds;
        if (away <= offlineStep) return; // clock moved back or an instant reload
        float seconds = (float)Math.Min(away, maxOfflineSeconds);
        LastOfflineSeconds = seconds;

        for (float t = 0f; t < seconds; t += offlineStep)
        {
            float dt = Mathf.Min(offlineStep, seconds - t);
            foreach (GardenBed bed in gardens)
                if (bed != null && bed.Plot != null && bed.isActiveAndEnabled) bed.Plot.Advance(dt);
            foreach (ProcessingStation st in stations)
                if (st != null && st.isActiveAndEnabled) st.Advance(dt);
            foreach (AnimalPen pen in pens)
                if (pen != null && pen.isActiveAndEnabled) pen.Advance(dt);
        }

        Debug.Log("Welcome back: simulated " + Mathf.RoundToInt(seconds) + " s away (cap " + maxOfflineSeconds + " s).", this);
    }

    private List<ItemDefinition> Items(List<string> ids)
    {
        List<ItemDefinition> list = new List<ItemDefinition>();
        if (ids == null) return list;
        foreach (string id in ids)
        {
            ItemDefinition item = itemCatalog.Find(d => d != null && d.ItemId == id);
            if (item != null) list.Add(item);
            else Debug.LogWarning("Save has unknown item '" + id + "'; skipped.", this);
        }
        return list;
    }

    private void RestoreItems(StackSave save, ItemContainer container)
    {
        if (save.items == null) return;
        foreach (string id in save.items)
        {
            ItemDefinition item = itemCatalog.Find(d => d != null && d.ItemId == id);
            if (item == null)
            {
                Debug.LogWarning("Save has unknown item '" + id + "'; skipped.", this);
                continue;
            }
            if (!ItemTransfer.TryProduce(container, item))
                break; // full: a bad save cannot overfill a container
        }
    }

    private static bool TryParse<T>(string value, out T result) where T : struct
    {
        return Enum.TryParse(value, out result) && Enum.IsDefined(typeof(T), result);
    }

    // ---------------- reset ----------------

    /// <summary>Deletes the save and restarts the scene as a brand-new game.</summary>
    public void ResetProgress()
    {
        suppressSaving = true;
        try
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Could not delete save: " + e.Message, this);
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
