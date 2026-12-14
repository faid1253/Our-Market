using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Expansion unlock graph and micro-tutorials (expansion spec §8).
///
/// Dependencies are data: each entry names a build pad and the pads that
/// must be built first. A pad's root (marker + built object) is shown only
/// when the starter journey is finished and every requirement is built;
/// building still uses the normal funding pads.
///
/// Tips: when a pad first appears its "announce" tip is shown (pointing at
/// the pad) until it is built or the tip times out; once built, its "how
/// to use it" tip is shown for a few seconds. Tips queue and wait for the
/// guide banner to be free, so the market keeps running and the starter
/// guide is never interrupted. Pads already visible when a game is loaded
/// are not announced again.
/// </summary>
public class ExpansionProgression : MonoBehaviour
{
    [Serializable]
    public class Entry
    {
        public ConstructionZone pad;
        public List<ConstructionZone> requires = new List<ConstructionZone>();
        [TextArea] public string announceTip = "";
        [TextArea] public string builtTip = "";
        [Tooltip("Optional: where the built tip points (defaults to the built object).")]
        public Transform builtTipTarget;
    }

    [SerializeField] private MarketProgression starter;
    [SerializeField] private GuideView guide;
    [SerializeField] private List<Entry> entries = new List<Entry>();

    [Header("Tips")]
    [SerializeField] private float announceSeconds = 8f;
    [SerializeField] private float builtSeconds = 7f;

    private class Tip
    {
        public string Text;
        public Transform Target;
        public float Seconds;
        public ConstructionZone EndsWhenBuilt;
    }

    private readonly Queue<Tip> tips = new Queue<Tip>();
    private readonly HashSet<ConstructionZone> announced = new HashSet<ConstructionZone>();
    private readonly HashSet<ConstructionZone> celebrated = new HashSet<ConstructionZone>();
    private Tip currentTip;
    private float tipTimer;
    private bool initialised;

    public IReadOnlyList<Entry> Entries => entries;
    public string CurrentTip => currentTip != null ? currentTip.Text : "";
    public int QueuedTips => tips.Count;

    private bool StarterDone => starter == null || starter.Step == OnboardingStep.Complete;

    /// <summary>
    /// Shows/hides every pad from current state right now, in list order,
    /// so a whole chain restored from a save resolves in one call.
    /// </summary>
    public void ResolveNow()
    {
        foreach (Entry e in entries)
        {
            if (e == null || e.pad == null) continue;
            bool available = IsAvailable(e);
            GameObject root = Root(e.pad);
            if (root.activeSelf != available)
                root.SetActive(available);
        }
    }

    /// <summary>Marks everything currently visible / built as already announced (after a load).</summary>
    public void MarkCurrentAsSeen()
    {
        foreach (Entry e in entries)
        {
            if (e == null || e.pad == null) continue;
            if (Root(e.pad).activeSelf) announced.Add(e.pad);
            if (e.pad.IsBuilt) celebrated.Add(e.pad);
        }
        initialised = true;
    }

    public bool IsAvailable(Entry e)
    {
        if (e == null || e.pad == null) return false;
        if (e.pad.IsBuilt) return true; // never hide something already built
        if (!StarterDone) return false;
        foreach (ConstructionZone r in e.requires)
            if (r != null && !r.IsBuilt) return false;
        return true;
    }

    private void Update()
    {
        ResolveNow();

        if (!initialised)
        {
            // First frame (after any load): existing pads are not news.
            MarkCurrentAsSeen();
            return;
        }

        foreach (Entry e in entries)
        {
            if (e == null || e.pad == null || !Root(e.pad).activeSelf) continue;

            if (!announced.Contains(e.pad))
            {
                announced.Add(e.pad);
                if (!e.pad.IsBuilt && !string.IsNullOrEmpty(e.announceTip))
                    tips.Enqueue(new Tip { Text = e.announceTip, Target = e.pad.transform, Seconds = announceSeconds, EndsWhenBuilt = e.pad });
            }

            if (e.pad.IsBuilt && !celebrated.Contains(e.pad))
            {
                celebrated.Add(e.pad);
                if (!string.IsNullOrEmpty(e.builtTip))
                {
                    Transform target = e.builtTipTarget != null ? e.builtTipTarget :
                        e.pad.BuiltObject != null ? e.pad.BuiltObject.transform : null;
                    tips.Enqueue(new Tip { Text = e.builtTip, Target = target, Seconds = builtSeconds });
                }
            }
        }

        UpdateTips();
    }

    private void UpdateTips()
    {
        if (guide == null || !StarterDone)
            return;

        if (currentTip != null)
        {
            tipTimer -= Time.deltaTime;
            bool done = tipTimer <= 0f || (currentTip.EndsWhenBuilt != null && currentTip.EndsWhenBuilt.IsBuilt);
            if (done)
            {
                currentTip = null;
                guide.Hide();
            }
            return;
        }

        // Wait for the starter's "market is open" message to finish.
        if (tips.Count == 0 || guide.BannerVisible)
            return;

        currentTip = tips.Dequeue();
        tipTimer = currentTip.Seconds;
        guide.Show(currentTip.Text, currentTip.Target);
    }

    private static GameObject Root(ConstructionZone pad)
    {
        return pad.transform.parent != null ? pad.transform.parent.gameObject : pad.gameObject;
    }
}
