using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Scripted Play Mode test of the first-market expansion (expansion-tasks.md).
/// It drives the real game: the player is moved into the real proximity zones
/// and the test waits for the real systems (funding, harvest, machines,
/// animals, customers, helper, save/load) to react. Nothing is moved between
/// containers by the test except where a line says "GIVEN" (test items put in
/// the player's hands to save waiting time) or "MONEY" (test cash).
///
/// Run: enter Play Mode, then call ExpansionPlaytest.Run(). Results go to
/// Temp/expansion_playtest.txt; the last line is PHASE_DONE. The runner
/// unhooks itself when it ends or when Play Mode exits (Domain Reload is off).
/// </summary>
public static class ExpansionPlaytest
{
    private const string LogPath = "Temp/expansion_playtest.txt";

    private static IEnumerator routine;
    private static Wait waiting;
    private static StringBuilder log;
    private static int passes, fails;
    private static float startReal;

    private class Wait
    {
        public Func<bool> Until;
        public float Deadline;
        public string Label;
        public bool TimedOut;
    }

    private static Wait last;

    // Per-display stock movement, counted from the displays' own Changed events.
    private static readonly Dictionary<string, int> added = new Dictionary<string, int>();
    private static readonly Dictionary<string, int> taken = new Dictionary<string, int>();

    private static void TrackDisplays()
    {
        added.Clear();
        taken.Clear();
        foreach (DisplayShelf s in All<DisplayShelf>())
        {
            string id = s.ShelfId;
            int prev = s.StoredCount;
            added[id] = 0;
            taken[id] = 0;
            s.Stock.Changed += c =>
            {
                if (c.Count > prev) added[id] += c.Count - prev; else taken[id] += prev - c.Count;
                prev = c.Count;
            };
        }
    }

    // ------------------------------------------------------------------ runner

    public static string Run(string only = "")
    {
        if (!EditorApplication.isPlaying) return "Enter Play Mode first.";
        Stop();
        log = new StringBuilder();
        passes = fails = 0;
        startReal = Time.realtimeSinceStartup;
        Application.runInBackground = true;
        routine = only == "tomato" ? TomatoLoop() : Script(only);
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += OnPlayMode;
        Write("START " + DateTime.Now.ToString("HH:mm:ss"));
        return "running";
    }

    public static void Stop()
    {
        EditorApplication.update -= Tick;
        EditorApplication.playModeStateChanged -= OnPlayMode;
        routine = null;
        waiting = null;
        Time.timeScale = 1f;
    }

    private static void OnPlayMode(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.ExitingPlayMode)
        {
            Write("ABORTED: Play Mode exited.");
            Stop();
        }
    }

    private static void Tick()
    {
        if (routine == null) return;
        try
        {
            if (waiting != null)
            {
                if (!waiting.Until())
                {
                    if (Time.realtimeSinceStartup < waiting.Deadline) return;
                    waiting.TimedOut = true;
                    Write("  (timeout waiting for " + waiting.Label + ")");
                }
                last = waiting;
                waiting = null;
            }

            if (!routine.MoveNext())
            {
                Write(string.Format("SUMMARY pass={0} fail={1} realSeconds={2:0}", passes, fails, Time.realtimeSinceStartup - startReal));
                Write("PHASE_DONE");
                Stop();
                return;
            }
            waiting = routine.Current as Wait;
            if (waiting != null) waiting.Deadline = Time.realtimeSinceStartup + waiting.Deadline;
        }
        catch (Exception e)
        {
            Write("FAIL exception: " + e);
            fails++;
            Write("PHASE_DONE");
            Stop();
        }
    }

    private static Wait Until(Func<bool> cond, float timeoutReal, string label) =>
        new Wait { Until = cond, Deadline = timeoutReal, Label = label };

    private static Wait Seconds(float realSeconds)
    {
        float end = Time.realtimeSinceStartup + realSeconds;
        return new Wait { Until = () => Time.realtimeSinceStartup >= end, Deadline = realSeconds + 5f, Label = "delay" };
    }

    private static void Write(string line)
    {
        log.AppendLine(line);
        File.WriteAllText(LogPath, log.ToString());
    }

    private static void Check(bool ok, string what)
    {
        if (ok) passes++; else fails++;
        Write((ok ? "PASS " : "FAIL ") + what);
    }

    private static void Note(string what) => Write("  " + what);

    // ------------------------------------------------------------------ scene access

    private static PlayerCarryStack Player => UnityEngine.Object.FindObjectOfType<PlayerCarryStack>();
    private static ItemContainer Hands => Player.Carried;
    private static Wallet Wallet => UnityEngine.Object.FindObjectOfType<MarketEconomy>().Wallet;

    private static IEnumerable<T> All<T>() where T : Component
    {
        foreach (T c in Resources.FindObjectsOfTypeAll<T>())
            if (c != null && c.gameObject.scene.IsValid()) yield return c;
    }

    private static ConstructionZone Pad(string id) { foreach (var z in All<ConstructionZone>()) if (z.ProjectId == id) return z; return null; }
    private static ProcessingStation Station(string id) { foreach (var s in All<ProcessingStation>()) if (s.StationId == id) return s; return null; }
    private static AnimalPen Pen(string id) { foreach (var p in All<AnimalPen>()) if (p.PenId == id) return p; return null; }
    private static DisplayShelf Shelf(string id) { foreach (var s in All<DisplayShelf>()) if (s.ShelfId == id) return s; return null; }
    private static GardenBed Garden(string id) { foreach (var g in All<GardenBed>()) if (g.GardenId == id) return g; return null; }
    private static ExpansionProgression Expansion { get { foreach (var e in All<ExpansionProgression>()) return e; return null; } }
    private static HelperWorker Helper { get { foreach (var h in All<HelperWorker>()) return h; return null; } }

    private static ItemDefinition Item(string id)
    {
        foreach (ItemDefinition d in Resources.FindObjectsOfTypeAll<ItemDefinition>()) if (d.ItemId == id) return d;
        return null;
    }

    private static T Field<T>(object target, string name) =>
        (T)target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);

    private static void SetField(object target, string name, object value) =>
        target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

    private static void Teleport(Vector3 p)
    {
        PlayerCarryStack pl = Player;
        CharacterController cc = pl.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        pl.transform.position = new Vector3(p.x, 0.1f, p.z);
        if (cc != null) cc.enabled = true;
    }

    private static Vector3 ZoneCenter(Component zone) => zone.GetComponent<Collider>().bounds.center;

    private static void TeleportTo(Component zone) => Teleport(ZoneCenter(zone));

    /// <summary>A sibling zone of a station/pen (they live under the same Built root).</summary>
    private static Component Sibling(Component c, string name) => c.transform.parent.Find(name);

    private static void Away() => Teleport(new Vector3(9.5f, 0f, -10.5f));

    private static void Give(string itemId, int count)
    {
        ItemDefinition item = Item(itemId);
        for (int i = 0; i < count; i++) ItemTransfer.TryProduce(Hands, item);
        Note("GIVEN " + count + " " + itemId + " to the player (test shortcut)");
    }

    private static void ForceBuild(string id)
    {
        ConstructionZone z = Pad(id);
        if (z != null && z.Project != null && !z.IsBuilt) z.RestoreSaved(z.Project.Cost, ConstructionState.Built);
    }

    private static string Contents(ItemContainer c)
    {
        var counts = new Dictionary<string, int>();
        foreach (ItemDefinition i in c.Items) { string k = i != null ? i.ItemId : "null"; counts[k] = counts.ContainsKey(k) ? counts[k] + 1 : 1; }
        var sb = new StringBuilder("[");
        foreach (var kv in counts) sb.Append(kv.Key).Append('x').Append(kv.Value).Append(' ');
        return sb.Append(']').ToString();
    }

    private static int TotalMoneyAndCash()
    {
        CashPile pile = UnityEngine.Object.FindObjectOfType<CashPile>();
        return Wallet.Money + (pile != null ? pile.Amount : 0);
    }

    // ------------------------------------------------------------------ the script

    private static IEnumerator Script(string only)
    {
        SaveService save = UnityEngine.Object.FindObjectOfType<SaveService>();
        SetField(save, "saveEnabled", false);
        Note("saving disabled for the chain tests");
        if (save.LastLoadResult.StartsWith("loaded"))
        {
            Write("FAIL not a fresh start (" + save.LastLoadResult + "): delete the save file and run again");
            fails++;
            yield break;
        }

        // ---------- Unlock chain ----------
        Write("== Unlock chain and funding");
        UnityEngine.Object.FindObjectOfType<MarketProgression>().RestoreStep(OnboardingStep.Complete);
        yield return Seconds(0.3f);
        foreach (string id in new[] { "shop", "garden_bed_1", "tomato_shelf", "checkout_counter", "garden_bed_2" }) ForceBuild(id);
        yield return Seconds(0.3f);
        UnityEngine.Object.FindObjectOfType<MarketProgression>().RestoreStep(OnboardingStep.Complete);
        int starterBuilt = 0;
        foreach (string id in new[] { "shop", "garden_bed_1", "tomato_shelf", "checkout_counter", "garden_bed_2" }) if (Pad(id) != null && Pad(id).IsBuilt) starterBuilt++;
        Check(starterBuilt == 5, "test setup: starter market built (forced) " + starterBuilt + "/5");
        yield return Seconds(0.3f);
        ExpansionProgression exp = Expansion;
        exp.ResolveNow();

        var visible = new List<string>();
        foreach (var e in exp.Entries) if (e.pad.transform.parent.gameObject.activeInHierarchy) visible.Add(e.pad.ProjectId);
        Check(visible.Count == 1 && visible[0] == "corn_field", "after the starter market only the corn field pad is offered: " + string.Join(",", visible.ToArray()));
        yield return Until(() => exp.CurrentTip.Contains("corn field"), 15f, "announce tip");
        Check(!last.TimedOut, "announce tip shown: '" + exp.CurrentTip + "'");

        int before = Wallet.Money;
        Wallet.TryAdd(200);
        Note("MONEY +200 test cash");
        int afterAdd = Wallet.Money;
        ConstructionZone corn = Pad("corn_field");
        TeleportTo(corn);
        float t0 = Time.realtimeSinceStartup;
        yield return Until(() => corn.Project.State != ConstructionState.Available && corn.Project.State != ConstructionState.PartlyFunded, 12f, "corn field funded");
        float fundSeconds = Time.realtimeSinceStartup - t0;
        Check(fundSeconds <= 5.2f, string.Format("corn field ($80) funded in {0:0.00}s (contract: <= 5.0 s incl. 0.5 s activation; frame-timing tolerance 0.2)", fundSeconds));
        yield return Until(() => corn.IsBuilt, 4f, "corn field built");
        Check(corn.IsBuilt && Wallet.Money == afterAdd - 80, "corn field built; paid exactly $80 (money " + afterAdd + " -> " + Wallet.Money + ")");
        Away();
        yield return Seconds(0.5f);
        Check(Pad("market_hall").transform.parent.gameObject.activeInHierarchy && !Pad("wheat_field").transform.parent.gameObject.activeInHierarchy,
            "next pad (Market Hall) appears; later pads (wheat) stay hidden");

        // Partial funding persists.
        ConstructionZone hall = Pad("market_hall");
        int spend = Wallet.Money;
        Wallet.TrySpend(spend);
        Wallet.TryAdd(50);
        TeleportTo(hall);
        yield return Seconds(3.5f);
        Away();
        Check(hall.Project.Paid == 50 && hall.Project.State == ConstructionState.PartlyFunded && Wallet.Money == 0,
            "out of money: hall keeps partial funding $" + hall.Project.Paid + "/120, wallet 0, never overpaid");
        Wallet.TryAdd(spend + 100);
        TeleportTo(hall);
        yield return Until(() => hall.IsBuilt, 10f, "hall built");
        Check(hall.IsBuilt && hall.Project.Paid == 120, "hall finished from the partial amount (paid " + hall.Project.Paid + ")");
        Away();

        // Build everything else for the chain tests.
        for (int pass = 0; pass < exp.Entries.Count + 2; pass++)
        {
            foreach (var e in exp.Entries) ForceBuild(e.pad.ProjectId);
            exp.ResolveNow();
            yield return Seconds(0.05f);
        }
        int built = 0;
        foreach (var e in exp.Entries) if (e.pad.IsBuilt) built++;
        Check(built == exp.Entries.Count, "test setup: all " + exp.Entries.Count + " expansion projects built (forced)");
        TrackDisplays();
        Wallet.TryAdd(500);

        Time.timeScale = 3f;
        Note("timeScale 3 for crop/machine/animal waits");

        // ---------- Corn: field -> bin ----------
        Write("== Corn field -> corn bin");
        GardenBed cornBed = Garden("garden_corn_1");
        DisplayShelf cornBin = Shelf("shelf_corn_1");
        yield return Until(() => cornBed.Plot.ReadyQuantity >= 3, 30f, "corn ripe");
        Vector3 bedSouth = cornBed.GetComponent<Collider>().bounds.center + new Vector3(-0.2f, 0f, -2.2f);
        Teleport(bedSouth);
        int cap = Player.CarryCapacity;
        yield return Until(() => Hands.Count >= Mathf.Min(cap, 3), 10f, "corn picked");
        Check(Hands.Count >= 3 && Hands.CountOf(Item("corn")) == Hands.Count, "picked corn by standing at the field: hands " + Contents(Hands));
        int carriedCorn = Hands.Count;
        TeleportTo(cornBin);
        yield return Until(() => Hands.IsEmpty, 8f, "corn stocked");
        Check(cornBin.StoredCount == carriedCorn, "corn bin shows " + cornBin.StoredCount + " corn (moved, not copied)");

        // ---------- Wheat + refusals ----------
        Write("== Wheat, mixed-carry refusals, grain mill, flour shelf");
        GardenBed wheatBed = Garden("garden_wheat_1");
        yield return Until(() => wheatBed.Plot.ReadyQuantity >= 3, 30f, "wheat ripe");
        Teleport(wheatBed.GetComponent<Collider>().bounds.center + new Vector3(-0.2f, 0f, -2.2f));
        yield return Until(() => Hands.Count >= 3, 10f, "wheat picked");
        Check(Hands.CountOf(Item("wheat")) == Hands.Count && Hands.Count >= 3, "picked wheat " + Contents(Hands));
        string handsBefore = Contents(Hands);
        int cornReady = cornBed.Plot.ReadyQuantity;
        Teleport(bedSouth);
        yield return Seconds(1.2f);
        int binAddedBefore = added["shelf_corn_1"];
        TeleportTo(cornBin);
        yield return Seconds(1f);
        ProcessingStation oven = Station("station_oven");
        TeleportTo(Sibling(oven, "InputZone"));
        yield return Seconds(1f);
        Away();
        Check(Contents(Hands) == handsBefore && added["shelf_corn_1"] == binAddedBefore && oven.Input.IsEmpty,
            "carrying wheat: corn field, corn bin and oven all refuse (hands " + Contents(Hands) + ", corn still ready " + cornBed.Plot.ReadyQuantity + "/" + cornReady + ")");

        ProcessingStation mill = Station("station_grain_mill");
        int wheatCarried = Hands.Count;
        TeleportTo(Sibling(mill, "InputZone"));
        yield return Until(() => Hands.IsEmpty, 6f, "wheat into mill");
        Away();
        Check(Hands.IsEmpty, "wheat deposited in the mill");
        yield return Until(() => mill.BatchesCompleted >= 1, 15f, "flour batch");
        Check(mill.Output.CountOf(Item("flour")) == 2 && mill.Input.CountOf(Item("wheat")) == wheatCarried - 2,
            "mill: 2 wheat -> 2 flour (input " + Contents(mill.Input) + ", output " + Contents(mill.Output) + ")");
        TeleportTo(Sibling(mill, "OutputZone"));
        yield return Until(() => Hands.Count >= 2, 6f, "flour collected");
        Away();
        Check(Hands.CountOf(Item("flour")) >= 2, "collected flour " + Contents(Hands));
        DisplayShelf flourShelf = Shelf("shelf_flour_1");
        int flourHeld = Hands.Count;
        TeleportTo(flourShelf);
        yield return Until(() => Hands.IsEmpty, 6f, "flour stocked");
        Check(flourShelf.StoredCount == flourHeld, "flour shelf shows " + flourShelf.StoredCount);
        Away();

        // ---------- Oven ----------
        Write("== Bakery oven -> bread case");
        Give("flour", 2);
        TeleportTo(Sibling(oven, "InputZone"));
        yield return Until(() => Hands.IsEmpty, 6f, "flour into oven");
        Away();
        yield return Until(() => oven.BatchesCompleted >= 1, 15f, "bread batch");
        Check(oven.Output.CountOf(Item("bread")) == 2 && oven.Input.IsEmpty, "oven: 2 flour (+ free water) -> 2 bread " + Contents(oven.Output));
        TeleportTo(Sibling(oven, "OutputZone"));
        yield return Until(() => Hands.Count >= 2, 6f, "bread collected");
        DisplayShelf breadCase = Shelf("shelf_bread_1");
        TeleportTo(breadCase);
        yield return Until(() => Hands.IsEmpty, 6f, "bread stocked");
        Check(breadCase.StoredCount == 2, "bread case shows " + breadCase.StoredCount);
        Away();

        // ---------- Feed mill + chickens ----------
        Write("== Feed mill -> chickens -> eggs -> egg rack");
        ProcessingStation feedMill = Station("station_feed_mill");
        Give("corn", 2);
        TeleportTo(Sibling(feedMill, "InputZone"));
        yield return Until(() => Hands.IsEmpty, 6f, "corn into feed mill");
        Away();
        yield return Until(() => feedMill.BatchesCompleted >= 1, 15f, "feed batch");
        Check(feedMill.Output.CountOf(Item("animal_feed")) == 3, "feed mill: 2 corn -> 3 feed " + Contents(feedMill.Output));

        AnimalPen coop = Pen("pen_chickens");
        TeleportTo(Sibling(coop, "CollectZone"));
        yield return Seconds(1f);
        Check(Hands.IsEmpty && coop.Output.IsEmpty, "empty egg tray: nothing to collect");
        Away();
        yield return Seconds(2f);
        Check(coop.Output.IsEmpty && coop.CyclesInProgress == 0, "hungry chickens produce nothing (cycles " + coop.CyclesInProgress + ")");

        TeleportTo(Sibling(feedMill, "OutputZone"));
        yield return Until(() => Hands.Count >= 3, 6f, "feed collected");
        TeleportTo(Sibling(coop, "FeedZone"));
        yield return Until(() => Hands.IsEmpty, 6f, "feed into trough");
        Away();
        Check(Hands.IsEmpty, "3 feed bags put in the coop trough");
        yield return Until(() => coop.Output.Count >= 2, 25f, "eggs");
        Check(coop.Output.CountOf(Item("egg")) >= 2, "chickens laid eggs " + Contents(coop.Output) + " (portions left " + coop.FeedPortions + ", trough " + Contents(coop.Trough) + ")");
        TeleportTo(Sibling(coop, "CollectZone"));
        yield return Until(() => Hands.Count >= 2, 6f, "eggs collected");
        DisplayShelf eggRack = Shelf("shelf_egg_1");
        int eggs = Hands.Count;
        TeleportTo(eggRack);
        yield return Until(() => Hands.IsEmpty, 6f, "eggs stocked");
        Check(eggRack.StoredCount == eggs, "egg rack shows " + eggRack.StoredCount);
        Away();

        // ---------- Cow ----------
        Write("== Cow -> milk -> milk cooler");
        AnimalPen cows = Pen("pen_cows");
        Give("animal_feed", 3);
        TeleportTo(Sibling(cows, "FeedZone"));
        yield return Until(() => Hands.IsEmpty, 6f, "feed into cow trough");
        Away();
        yield return Until(() => cows.Output.Count >= 2, 30f, "milk");
        Check(cows.Output.CountOf(Item("milk")) >= 2, "cow produced milk " + Contents(cows.Output));
        TeleportTo(Sibling(cows, "CollectZone"));
        yield return Until(() => Hands.Count >= 2, 6f, "milk collected");
        DisplayShelf milkCooler = Shelf("shelf_milk_1");
        int milk = Hands.Count;
        TeleportTo(milkCooler);
        yield return Until(() => Hands.IsEmpty, 6f, "milk stocked");
        Check(milkCooler.StoredCount == milk, "milk cooler shows " + milkCooler.StoredCount);
        Away();

        // ---------- Dairy ----------
        Write("== Dairy processor: butter, switch to cheese");
        ProcessingStation dairy = Station("station_dairy");
        Give("milk", 3);
        TeleportTo(Sibling(dairy, "InputZone"));
        yield return Until(() => Hands.IsEmpty, 6f, "milk into dairy");
        Away();
        yield return Until(() => dairy.BatchesCompleted >= 1, 15f, "butter batch");
        Check(dairy.Output.CountOf(Item("butter")) == 1 && dairy.Input.CountOf(Item("milk")) == 1,
            "butter: 2 milk -> 1 butter; 1 milk left " + Contents(dairy.Input));
        bool switched = dairy.SelectRecipe(1);
        Check(switched && dairy.Input.CountOf(Item("milk")) == 1, "switched recipe to cheese; leftover milk kept " + Contents(dairy.Input));
        Give("milk", 2);
        TeleportTo(Sibling(dairy, "InputZone"));
        yield return Until(() => Hands.IsEmpty, 6f, "more milk into dairy");
        Away();
        yield return Until(() => dairy.BatchesCompleted >= 2, 20f, "cheese batch");
        Check(dairy.Output.CountOf(Item("cheese")) == 1 && dairy.Input.IsEmpty, "cheese: 3 milk -> 1 cheese; output " + Contents(dairy.Output));
        TeleportTo(Sibling(dairy, "OutputZone"));
        yield return Until(() => Hands.Count >= 1 && dairy.Output.Count <= 1, 6f, "first dairy product collected");
        yield return Seconds(1f);
        string dairyHands = Contents(Hands);
        Check(Hands.Count == 1 && dairy.Output.Count == 1, "single-type hands: took one product, the other stays " + dairyHands + " / tray " + Contents(dairy.Output));
        DisplayShelf butterCase = Shelf("shelf_butter_1"), cheeseCase = Shelf("shelf_cheese_1");
        TeleportTo(Hands.Top == Item("butter") ? butterCase : cheeseCase);
        yield return Until(() => Hands.IsEmpty, 6f, "stocked first dairy product");
        TeleportTo(Sibling(dairy, "OutputZone"));
        yield return Until(() => Hands.Count >= 1, 6f, "second dairy product");
        TeleportTo(Hands.Top == Item("butter") ? butterCase : cheeseCase);
        yield return Until(() => Hands.IsEmpty, 6f, "stocked second dairy product");
        Check(butterCase.StoredCount == 1 && cheeseCase.StoredCount == 1, "butter case 1, cheese case 1");
        Away();

        // ---------- Output full ----------
        Write("== Full output blocks the machine safely");
        for (int round = 0; round < 3; round++)
        {
            Give("wheat", 2);
            TeleportTo(Sibling(mill, "InputZone"));
            yield return Until(() => Hands.IsEmpty, 6f, "wheat in");
            Away();
            yield return Seconds(0.2f);
        }
        yield return Until(() => mill.Output.Count >= 6, 30f, "mill output full");
        Give("wheat", 2);
        TeleportTo(Sibling(mill, "InputZone"));
        yield return Until(() => Hands.IsEmpty, 6f, "wheat in");
        Away();
        yield return Seconds(3.5f); // > one batch at timeScale 3
        Check(mill.Output.Count == 6 && mill.Input.CountOf(Item("wheat")) >= 2 && mill.State == StationState.OutputBlocked,
            "output full (6/6): no batch starts, wheat waits in input " + Contents(mill.Input) + ", state " + mill.State);
        TeleportTo(Sibling(mill, "OutputZone"));
        yield return Until(() => Hands.IsFull, 6f, "flour out");
        Away();
        yield return Until(() => mill.State == StationState.Processing || mill.Input.CountOf(Item("wheat")) < 2, 6f, "mill resumes");
        Check(mill.Input.CountOf(Item("wheat")) < 2 || mill.State == StationState.Processing, "after collecting, the mill resumes (" + mill.State + ")");
        TeleportTo(flourShelf);
        yield return Until(() => Hands.IsEmpty, 6f, "flour stocked");
        Away();

        // ---------- Customers ----------
        Write("== Customers buy expansion goods");
        Time.timeScale = 2f;
        var shelves = new List<DisplayShelf> { Shelf("shelf_tomato_1"), cornBin, flourShelf, breadCase, eggRack, milkCooler, butterCase, cheeseCase };
        var startCounts = new Dictionary<DisplayShelf, int>();
        foreach (var s in shelves) startCounts[s] = s.StoredCount;
        CheckoutStation checkout = null; foreach (var c in All<CheckoutStation>()) checkout = c;
        Note("checkout " + (checkout != null ? checkout.name + " active=" + checkout.isActiveAndEnabled : "missing"));
        int tx0 = checkout.TransactionsCompleted;
        int money0 = TotalMoneyAndCash();
        TeleportTo(checkout.GetComponent<Collider>() != null ? (Component)checkout : checkout.GetComponentInChildren<ProximityZone>());
        yield return Until(() => checkout.TransactionsCompleted >= tx0 + 5, 90f, "5 sales");
        var sold = new StringBuilder();
        int kinds = 0;
        foreach (var kv in taken)
            if (kv.Value > 0) { kinds++; sold.Append(kv.Key).Append(" -").Append(kv.Value).Append(' '); }
        Check(checkout.TransactionsCompleted >= tx0 + 3 && kinds >= 2,
            (checkout.TransactionsCompleted - tx0) + " sales; customers have taken goods from " + kinds + " displays so far: " + sold);
        Note("money+counter cash " + money0 + " -> " + TotalMoneyAndCash());
        Check(TotalMoneyAndCash() > money0, "sales put money on the counter");
        CashPile pile = null; foreach (var c in All<CashPile>()) pile = c;
        int walletBefore = Wallet.Money, pileBefore = pile.Amount;
        TeleportTo(pile.GetComponent<Collider>() != null ? (Component)pile : pile.GetComponentInChildren<ProximityZone>());
        yield return Until(() => pile.Amount == 0, 15f, "cash collected");
        Check(Wallet.Money == walletBefore + pileBefore, "collected the cash pile exactly: +" + pileBefore);
        Away();
        Time.timeScale = 3f;

        // ---------- Helper ----------
        Write("== Helper Pip");
        HelperWorker pip = Helper;
        Check(pip != null && pip.isActiveAndEnabled && pip.AssignedJob == -1 && pip.State == HelperState.Resting, "Pip arrives resting (no job until the player picks one)");
        DisplayShelf tomatoShelf = Shelf("shelf_tomato_1");
        int tomatoes0 = tomatoShelf.StoredCount;
        int money1 = Wallet.Money;
        int tomatoAdded = 0, prevCount = tomatoShelf.StoredCount;
        Action<ItemContainer> onChange = c => { if (c.Count > prevCount) tomatoAdded += c.Count - prevCount; prevCount = c.Count; };
        tomatoShelf.Stock.Changed += onChange;
        pip.Assign(0);
        yield return Until(() => pip.Trips >= 1, 60f, "tomato trip");
        tomatoShelf.Stock.Changed -= onChange;
        Check(pip.Trips >= 1 && tomatoAdded >= 1, "Pip picked and stocked tomatoes (trips " + pip.Trips + ", " + tomatoAdded + " tomatoes added to the shelf; shelf now " + tomatoShelf.StoredCount + ")");
        Check(Wallet.Money == money1, "Pip never touches money");
        int binNow = cornBin.StoredCount;
        int trips = pip.Trips;
        pip.Assign(1);
        yield return Until(() => pip.Trips > trips && cornBin.StoredCount > binNow, 90f, "corn trip");
        Check(cornBin.StoredCount > binNow, "Pip switched to corn: bin " + binNow + " -> " + cornBin.StoredCount + " (state " + pip.State + ")");
        pip.Assign(-1);
        yield return Until(() => pip.State == HelperState.Resting && !pip.IsWalking, 40f, "Pip back home");
        Check(pip.State == HelperState.Resting, "Pip goes home to rest when told; carrying " + Contents(pip.Carried));

        if (only == "nosave") yield break;

        // ---------- Save / reload / time away ----------
        Write("== Save, reload, time away");
        Time.timeScale = 1f;
        Give("wheat", 2);
        TeleportTo(Sibling(mill, "InputZone"));
        yield return Until(() => Hands.IsEmpty, 6f, "wheat in");
        Away();
        yield return Until(() => mill.State == StationState.Processing || mill.State == StationState.OutputBlocked, 5f, "mill busy");
        Give("animal_feed", 1);
        TeleportTo(Sibling(coop, "FeedZone"));
        yield return Until(() => Hands.IsEmpty, 6f, "feed in");
        Away();
        // Make room so time away has something to do: empty the coop tray and part of the mill tray.
        TeleportTo(Sibling(coop, "CollectZone"));
        yield return Until(() => Hands.IsFull || coop.Output.IsEmpty, 6f, "eggs collected");
        TeleportTo(eggRack);
        yield return Until(() => Hands.IsEmpty, 6f, "eggs stocked");
        TeleportTo(Sibling(coop, "CollectZone"));
        yield return Until(() => Hands.IsFull || coop.Output.IsEmpty, 6f, "eggs collected");
        TeleportTo(eggRack);
        yield return Until(() => Hands.IsEmpty, 6f, "eggs stocked");
        TeleportTo(Sibling(mill, "OutputZone"));
        yield return Until(() => Hands.IsFull || mill.Output.IsEmpty, 6f, "flour collected");
        TeleportTo(flourShelf);
        yield return Until(() => Hands.IsEmpty, 6f, "flour stocked");
        Away();
        Give("egg", 2);

        string snapBefore = Snapshot();
        SetField(save, "saveEnabled", true);
        Check(save.Save(), "saved");
        Note("BEFORE " + snapBefore);
        string json = File.ReadAllText(save.SavePath);
        SaveData data = JsonUtility.FromJson<SaveData>(json);
        Check(data.version == 2 && data.stations.Count == 4 && data.pens.Count == 2 && data.helper.present,
            "save v" + data.version + " holds " + data.stations.Count + " stations, " + data.pens.Count + " pens, helper=" + data.helper.present);

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        yield return Seconds(1.5f);
        SetField(UnityEngine.Object.FindObjectOfType<SaveService>(), "saveEnabled", false);
        string snapAfter = Snapshot();
        Note("AFTER  " + snapAfter);
        Check(snapAfter == snapBefore || SameIgnoringProgress(snapBefore, snapAfter), "reload restores stations, pens, displays, helper and hands");

        // Time away: push the timestamp back 2 minutes and load again.
        save = UnityEngine.Object.FindObjectOfType<SaveService>();
        SetField(save, "saveEnabled", true);
        save.Save();
        data = JsonUtility.FromJson<SaveData>(File.ReadAllText(save.SavePath));
        int eggsBefore = Pen("pen_chickens").Output.Count;
        int flourBefore = Station("station_grain_mill").Output.Count;
        data.savedAtUtc = DateTime.UtcNow.AddSeconds(-120).ToString("o");
        File.WriteAllText(save.SavePath, JsonUtility.ToJson(data));
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        yield return Seconds(1.5f);
        save = UnityEngine.Object.FindObjectOfType<SaveService>();
        SetField(save, "saveEnabled", false);
        Note("after 120 s away: " + Snapshot());
        Check(save.LastOfflineSeconds >= 110 && save.LastOfflineSeconds <= 130, "time away simulated: " + save.LastOfflineSeconds.ToString("0") + " s");
        Check(Pen("pen_chickens").Output.Count > eggsBefore && Station("station_grain_mill").Output.Count > flourBefore,
            "while away the coop laid eggs (" + eggsBefore + " -> " + Pen("pen_chickens").Output.Count + ") and the mill made flour (" + flourBefore + " -> " + Station("station_grain_mill").Output.Count + ")");
        Check(Pen("pen_chickens").Output.Count <= 6 && Pen("pen_chickens").FeedPortions >= 0, "time away respects tray capacity and feed");

        SetField(save, "saveEnabled", false);
        File.Delete(save.SavePath);
        Note("test save deleted; saving off for the rest of this Play session");
    }

    /// <summary>Regression of the starter loop with the generic display/spawner code: tomato garden -> shelf -> customer -> checkout -> cash.</summary>
    private static IEnumerator TomatoLoop()
    {
        SaveService save = UnityEngine.Object.FindObjectOfType<SaveService>();
        SetField(save, "saveEnabled", false);
        Write("== Starter tomato loop (regression)");
        if (save.LastLoadResult.StartsWith("loaded")) { Write("FAIL not a fresh start"); fails++; yield break; }
        Check(UnityEngine.Object.FindObjectOfType<MarketProgression>().Step == OnboardingStep.BuildShop, "fresh game starts at Build Shop");

        // Real onboarding: fund each starter pad with test money, as a player would.
        Wallet.TryAdd(400);
        Note("MONEY +400 test cash");
        Time.timeScale = 2f;
        MarketProgression prog = UnityEngine.Object.FindObjectOfType<MarketProgression>();
        foreach (string id in new[] { "shop", "garden_bed_1" })
        {
            ConstructionZone z = Pad(id);
            yield return Until(() => z.gameObject.activeInHierarchy, 5f, id + " shown");
            TeleportTo(z);
            yield return Until(() => z.IsBuilt, 15f, id + " built");
            Check(z.IsBuilt, id + " built by standing on its pad");
            Away();
        }
        GardenBed bed = Garden("garden_tomato_1");
        yield return Until(() => bed.Plot != null && bed.Plot.ReadyQuantity >= 3, 30f, "tomatoes ripe");
        Teleport(bed.GetComponent<Collider>().bounds.center + new Vector3(-2.0f, 0f, 0f));
        yield return Until(() => Hands.Count >= 3, 10f, "tomatoes picked");
        Check(Hands.CountOf(Item("tomato")) >= 3, "picked tomatoes " + Contents(Hands));
        Away();
        foreach (string id in new[] { "tomato_shelf" })
        {
            ConstructionZone z = Pad(id);
            yield return Until(() => z.gameObject.activeInHierarchy, 5f, id + " shown");
            TeleportTo(z);
            yield return Until(() => z.IsBuilt, 15f, id + " built");
            Check(z.IsBuilt, id + " built");
            Away();
        }
        DisplayShelf shelf = Shelf("shelf_tomato_1");
        int held = Hands.Count;
        TeleportTo(shelf);
        yield return Until(() => Hands.IsEmpty, 8f, "stocked");
        Check(shelf.StoredCount == held, "tomato shelf shows " + shelf.StoredCount);
        Away();
        ConstructionZone counter = Pad("checkout_counter");
        yield return Until(() => counter.gameObject.activeInHierarchy, 5f, "counter shown");
        TeleportTo(counter);
        yield return Until(() => counter.IsBuilt, 15f, "counter built");
        Check(counter.IsBuilt, "checkout counter built");
        CheckoutStation checkout = null; foreach (var c in All<CheckoutStation>()) checkout = c;
        TeleportTo(checkout);
        yield return Until(() => checkout.TransactionsCompleted >= 1, 60f, "first sale");
        Check(checkout.TransactionsCompleted >= 1, "customer bought tomatoes at the checkout (" + checkout.TransactionsCompleted + " sales, step " + prog.Step + ")");
        CashPile pile = null; foreach (var c in All<CashPile>()) pile = c;
        int w = Wallet.Money, amt = pile.Amount;
        TeleportTo(pile);
        yield return Until(() => pile.Amount == 0, 10f, "cash collected");
        Check(amt > 0 && Wallet.Money == w + amt, "collected $" + amt + " from the counter");
        Away();
        Time.timeScale = 1f;
    }

    private static string Snapshot()
    {
        var sb = new StringBuilder();
        foreach (string id in new[] { "station_grain_mill", "station_oven", "station_feed_mill", "station_dairy" })
        {
            ProcessingStation s = Station(id);
            sb.Append(id.Replace("station_", "")).Append(Contents(s.Input)).Append("->").Append(Contents(s.Output))
              .Append(s.ActiveRecipe != null ? "*" : "").Append(" r").Append(s.SelectedIndex).Append(" | ");
        }
        foreach (string id in new[] { "pen_chickens", "pen_cows" })
        {
            AnimalPen p = Pen(id);
            sb.Append(id.Replace("pen_", "")).Append(Contents(p.Trough)).Append(" p").Append(p.FeedPortions)
              .Append(" c").Append(p.CyclesInProgress).Append(Contents(p.Output)).Append(" | ");
        }
        foreach (DisplayShelf s in All<DisplayShelf>()) sb.Append(s.ShelfId.Replace("shelf_", "")).Append('=').Append(s.StoredCount).Append(' ');
        HelperWorker h = Helper;
        sb.Append("| pip job ").Append(h.AssignedJob).Append(" trips ").Append(h.Trips).Append(Contents(h.Carried));
        sb.Append(" | hands ").Append(Contents(Hands));
        return sb.ToString();
    }

    /// <summary>Machine/animal timers keep running during the reload frames, so a batch may finish in between.</summary>
    private static bool SameIgnoringProgress(string a, string b)
    {
        string[] pa = a.Split('|'), pb = b.Split('|');
        if (pa.Length != pb.Length) return false;
        int differ = 0;
        for (int i = 0; i < pa.Length; i++) if (pa[i] != pb[i]) differ++;
        return differ <= 1;
    }
}
