using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Right-edge collapsible icon panel (spec §12): Upgrades, Build,
/// Expand (future), Friends (future), Settings.
///
/// Builds its own UGUI at start under this RectTransform (place it inside
/// the SafeArea, stretched). Pages read the real game objects while open
/// (refreshed a few times a second) and keep no counts of their own.
/// Buying still happens on the in-world pads (owner decision); the panel
/// shows status and where to go.
/// Expand and Friends are explicit placeholders: no networking.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SidePanel : MonoBehaviour
{
    [SerializeField] private Font font;
    [SerializeField] private GameSettings settings;
    [SerializeField] private SaveService saveService;
    [SerializeField] private List<UpgradeZone> upgrades = new List<UpgradeZone>();
    [SerializeField] private List<ConstructionZone> constructions = new List<ConstructionZone>();
    [Tooltip("Helper whose job can be chosen on the Upgrades page (optional).")]
    [SerializeField] private HelperWorker helper;
    [Tooltip("Machines with more than one recipe get recipe buttons on the Upgrades page.")]
    [SerializeField] private List<ProcessingStation> stations = new List<ProcessingStation>();
    [SerializeField] private ExpansionProgression expansion;

    [Header("Look")]
    [SerializeField] private float iconSize = 118f;
    [SerializeField] private Vector2 pageSize = new Vector2(640f, 760f);
    [SerializeField] private Color iconColor = new Color(0.98f, 0.93f, 0.80f, 0.95f);
    [SerializeField] private Color iconActiveColor = new Color(1f, 0.78f, 0.30f, 1f);
    [SerializeField] private Color pageColor = new Color(0.99f, 0.96f, 0.88f, 0.97f);
    [SerializeField] private Color inkColor = new Color(0.30f, 0.18f, 0.08f);
    [SerializeField] private float refreshInterval = 0.25f;

    private enum Page { None = -1, Upgrades, Build, Expand, Friends, Settings }

    private static readonly string[] PageGlyphs = { "▲", "■", "+", "☺", "≡" };
    private static readonly string[] PageNames = { "Upgrades", "Build", "Expand", "Friends", "Settings" };

    private RectTransform column;
    private Text collapseLabel;
    private readonly List<Image> iconImages = new List<Image>();
    private RectTransform pageRoot;
    private Text pageTitle;
    private RectTransform pageBody;
    private readonly List<Text> rows = new List<Text>();

    private class Choice
    {
        public Image Image;
        public System.Func<bool> Selected;
        public System.Func<bool> Available;
    }
    private readonly List<Choice> choices = new List<Choice>();

    private Page openPage = Page.None;
    private bool collapsed;
    private float refreshTimer;

    public bool IsCollapsed => collapsed;
    public bool IsPageOpen => openPage != Page.None;
    public string OpenPageName => openPage == Page.None ? "" : PageNames[(int)openPage];

    private void Awake()
    {
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        Build();
        Close();
    }

    private void Update()
    {
        if (openPage != Page.Upgrades && openPage != Page.Build && openPage != Page.Expand)
            return;

        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer <= 0f)
        {
            refreshTimer = refreshInterval;
            RefreshRows();
        }
    }

    // ---------- public actions (buttons; also usable from tests) ----------

    public void Toggle(int pageIndex)
    {
        GameAudio.Play(GameSfx.UiClick);
        Page page = (Page)pageIndex;
        if (page == openPage) Close();
        else Open(page);
    }

    public void SetCollapsed(bool value)
    {
        collapsed = value;
        for (int i = 0; i < iconImages.Count; i++)
            iconImages[i].gameObject.SetActive(!collapsed);
        collapseLabel.text = collapsed ? "◄" : "►";
        if (collapsed) Close();
    }

    public void Close()
    {
        openPage = Page.None;
        pageRoot.gameObject.SetActive(false);
        UpdateIconColors();
        if (settings != null) settings.Save();
    }

    private void Open(Page page)
    {
        openPage = page;
        pageRoot.gameObject.SetActive(true);
        pageTitle.text = PageNames[(int)page];
        ClearBody();

        switch (page)
        {
            case Page.Upgrades:
                refreshTimer = 0f;
                RefreshRows();
                AddChoiceRows();
                RefreshChoices();
                break;
            case Page.Build:
                refreshTimer = 0f;
                RefreshRows();
                break;
            case Page.Expand:
                refreshTimer = 0f;
                RefreshRows();
                break;
            case Page.Friends:
                AddRow("<b>Play with friends</b>\nInviting friends to your market is planned for a future update.", 30);
                AddRow("<i>Not connected - offline only</i>", 28);
                break;
            case Page.Settings:
                AddSlider("Master volume", settings != null ? settings.MasterVolume : 1f, v => { if (settings != null) settings.SetMasterVolume(v); });
                AddSlider("Music", settings != null ? settings.MusicVolume : 0.5f, v => { if (settings != null) settings.SetMusicVolume(v); });
                AddSlider("Sound effects", settings != null ? settings.SfxVolume : 0.8f, v => { if (settings != null) settings.SetSfxVolume(v); });
                if (saveService != null)
                    AddResetButton();
                break;
        }

        UpdateIconColors();
    }

    // ---------- page content ----------

    private void RefreshRows()
    {
        if (openPage == Page.Upgrades)
        {
            EnsureRows(upgrades.Count + 1);
            for (int i = 0; i < upgrades.Count; i++)
                rows[i].text = UpgradeRow(upgrades[i]);
            rows[upgrades.Count].text = HelperRow();
            RefreshChoices();
        }
        else if (openPage == Page.Expand)
        {
            EnsureRows(2);
            rows[0].text = MarketProgressRow();
            rows[1].text = "<b>New shops</b>\n<size=24>A second business (like a pizza shop) opens in a later update, once this market is well grown.</size>";
        }
        else if (openPage == Page.Build)
        {
            EnsureRows(constructions.Count);
            for (int i = 0; i < constructions.Count; i++)
                rows[i].text = BuildRow(constructions[i]);
        }
    }

    private string HelperRow()
    {
        if (helper == null)
            return "<b>Helper</b>\n<size=24>Not available</size>";
        if (!helper.gameObject.activeInHierarchy)
            return "<b>Helper</b>\n<size=24>Build the Helper's Hut to hire a helper</size>";
        return "<b>" + helper.WorkerName + "</b>  (" + helper.AssignedName + ")\n<size=24>Mood: " + helper.Mood +
               "   Trips: " + helper.Trips + "</size>";
    }

    private string MarketProgressRow()
    {
        if (expansion == null)
            return "<b>Market progress</b>";
        int built = 0, total = 0;
        string next = "";
        foreach (ExpansionProgression.Entry e in expansion.Entries)
        {
            if (e == null || e.pad == null) continue;
            total++;
            if (e.pad.IsBuilt) built++;
            else if (next.Length == 0 && expansion.IsAvailable(e)) next = e.pad.DisplayName.Replace("\n", " ");
        }
        return "<b>Market progress</b>  " + built + " / " + total + " built\n<size=24>" +
               (next.Length > 0 ? "Next: " + next : built == total && total > 0 ? "Everything is built!" : "Finish your starter market first") + "</size>";
    }

    // Helper job buttons and recipe buttons (deliberate choices; menus are allowed here).
    private void AddChoiceRows()
    {
        choices.Clear();

        if (helper != null)
        {
            List<string> labels = new List<string> { "Rest" };
            for (int i = 0; i < helper.Jobs.Count; i++) labels.Add(helper.Jobs[i].displayName);
            RectTransform row = MakeChoiceRow("HelperJobs");
            for (int i = 0; i < labels.Count; i++)
            {
                int job = i - 1;
                AddChoiceButton(row, labels[i], () => helper.Assign(job),
                    () => helper.AssignedJob == job, () => helper.gameObject.activeInHierarchy);
            }
        }

        foreach (ProcessingStation st in stations)
        {
            if (st == null || st.Recipes.Count < 2) continue;
            ProcessingStation station = st;
            Text label = MakeText("RecipeLabel", pageBody, "<b>" + st.DisplayName + "</b>  makes:", 28, TextAnchor.LowerLeft);
            label.gameObject.AddComponent<LayoutElement>().minHeight = 40f;
            RectTransform row = MakeChoiceRow(st.DisplayName + "Recipes");
            for (int i = 0; i < st.Recipes.Count; i++)
            {
                int index = i;
                AddChoiceButton(row, st.Recipes[i].DisplayName, () => station.SelectRecipe(index),
                    () => station.SelectedIndex == index, () => station.gameObject.activeInHierarchy);
            }
        }
    }

    private RectTransform MakeChoiceRow(string name)
    {
        RectTransform row = MakeRect(name, pageBody);
        HorizontalLayoutGroup h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 10f;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = true;
        h.childForceExpandHeight = true;
        row.gameObject.AddComponent<LayoutElement>().minHeight = 66f;
        return row;
    }

    private void AddChoiceButton(RectTransform row, string label, System.Action onClick, System.Func<bool> selected, System.Func<bool> available)
    {
        Button b = MakeButton(label, row, label, "", out Image img, out Text t);
        t.fontSize = 26;
        b.onClick.AddListener(() =>
        {
            GameAudio.Play(GameSfx.UiClick);
            if (available()) onClick();
            RefreshChoices();
        });
        choices.Add(new Choice { Image = img, Selected = selected, Available = available });
    }

    private void RefreshChoices()
    {
        foreach (Choice c in choices)
        {
            if (c.Image == null) continue;
            bool on = c.Available();
            c.Image.color = !on ? new Color(0.85f, 0.82f, 0.76f, 0.6f) : c.Selected() ? iconActiveColor : iconColor;
        }
    }

    private static string UpgradeRow(UpgradeZone zone)
    {
        if (zone == null || zone.Definition == null)
            return "-";

        UpgradeDefinition def = zone.Definition;
        string head = "<b>" + def.DisplayName + "</b>   Lv " + zone.Level + " / " + def.LevelCount;

        if (!zone.gameObject.activeInHierarchy)
            return head + "\n<size=24>Unlocks after your first sale</size>";
        if (zone.IsMaxed)
            return head + "\n<size=24>MAX</size>";

        ConstructionProject p = zone.CurrentProject;
        string price = p != null ? "$" + p.Paid + " / $" + p.Cost : "$" + def.CostOfLevel(zone.Level);
        return head + "\n<size=24>Next level " + price + " - stand on its pad in the shop</size>";
    }

    private static string BuildRow(ConstructionZone zone)
    {
        if (zone == null)
            return "-";

        string head = "<b>" + zone.DisplayName.Replace("\n", " ") + "</b>";
        ConstructionProject p = zone.Project;

        if (p == null || !zone.gameObject.activeInHierarchy && p.State != ConstructionState.Built)
            return head + "\n<size=24>Locked - keep growing your market</size>";

        switch (p.State)
        {
            case ConstructionState.Built: return head + "\n<size=24>Built</size>";
            case ConstructionState.Building: return head + "\n<size=24>Building...</size>";
            case ConstructionState.Locked: return head + "\n<size=24>Locked - keep growing your market</size>";
            default: return head + "\n<size=24>$" + p.Paid + " / $" + p.Cost + " - stand on its pad to pay</size>";
        }
    }

    private void EnsureRows(int count)
    {
        while (rows.Count < count) AddRow("", 30);
        for (int i = 0; i < rows.Count; i++) rows[i].gameObject.SetActive(i < count);
    }

    private Text AddRow(string text, int size)
    {
        Text t = MakeText("Row", pageBody, text, size, TextAnchor.UpperLeft);
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        LayoutElement le = t.gameObject.AddComponent<LayoutElement>();
        le.minHeight = 84f;
        rows.Add(t);
        return t;
    }

    private void AddSlider(string label, float value, UnityEngine.Events.UnityAction<float> onChange)
    {
        AddRow("<b>" + label + "</b>", 30).GetComponent<LayoutElement>().minHeight = 40f;

        GameObject go = DefaultControls.CreateSlider(new DefaultControls.Resources());
        go.name = label + " Slider";
        go.transform.SetParent(pageBody, false);
        go.AddComponent<LayoutElement>().minHeight = 64f;

        Slider slider = go.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = value;
        slider.onValueChanged.AddListener(onChange);

        // Chunky, touch-friendly styling.
        Image[] images = go.GetComponentsInChildren<Image>(true);
        foreach (Image img in images)
        {
            if (img.name == "Background") img.color = new Color(0.85f, 0.78f, 0.62f);
            else if (img.name == "Fill") img.color = new Color(0.95f, 0.62f, 0.20f);
            else if (img.name == "Handle") { img.color = inkColor; img.rectTransform.sizeDelta = new Vector2(44f, 0f); }
        }
    }

    // Two taps: the first arms it (label changes), the second resets.
    private void AddResetButton()
    {
        Button b = MakeButton("Reset", pageBody, "Reset progress", "", out Image img, out Text label);
        img.color = new Color(0.93f, 0.80f, 0.74f);
        label.fontSize = 28;
        b.gameObject.AddComponent<LayoutElement>().minHeight = 70f;

        bool armed = false;
        b.onClick.AddListener(() =>
        {
            GameAudio.Play(GameSfx.UiClick);
            if (!armed)
            {
                armed = true;
                label.text = "Tap again to erase your market";
                img.color = new Color(0.95f, 0.55f, 0.45f);
                return;
            }
            saveService.ResetProgress();
        });
    }

    private void ClearBody()
    {
        rows.Clear();
        choices.Clear();
        // Detach and hide now: Destroy only happens at the end of the frame.
        for (int i = pageBody.childCount - 1; i >= 0; i--)
        {
            GameObject child = pageBody.GetChild(i).gameObject;
            child.SetActive(false);
            child.transform.SetParent(null, false);
            Destroy(child);
        }
    }

    private void UpdateIconColors()
    {
        for (int i = 0; i < iconImages.Count; i++)
            iconImages[i].color = (int)openPage == i ? iconActiveColor : iconColor;
    }

    // ---------- construction of the UI ----------

    private void Build()
    {
        RectTransform root = (RectTransform)transform;

        // Icon column on the right edge, vertically centred.
        column = MakeRect("IconColumn", root);
        column.anchorMin = column.anchorMax = new Vector2(1f, 0.5f);
        column.pivot = new Vector2(1f, 0.5f);
        column.anchoredPosition = new Vector2(-18f, 0f);
        column.sizeDelta = new Vector2(iconSize, (iconSize + 14f) * (PageNames.Length + 1));
        VerticalLayoutGroup v = column.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 14f;
        v.childAlignment = TextAnchor.MiddleCenter;
        v.childControlWidth = v.childControlHeight = false;
        v.childForceExpandWidth = v.childForceExpandHeight = false;

        Button collapse = MakeButton("Collapse", column, "►", "", out Image collapseImg, out collapseLabel);
        collapseImg.rectTransform.sizeDelta = new Vector2(iconSize, iconSize * 0.55f);
        collapse.onClick.AddListener(() => { GameAudio.Play(GameSfx.UiClick); SetCollapsed(!collapsed); });

        for (int i = 0; i < PageNames.Length; i++)
        {
            int index = i;
            Button b = MakeButton(PageNames[i], column, PageGlyphs[i], PageNames[i], out Image img, out _);
            b.onClick.AddListener(() => Toggle(index));
            iconImages.Add(img);
        }

        // Page to the left of the column.
        pageRoot = MakeRect("Page", root);
        pageRoot.anchorMin = pageRoot.anchorMax = new Vector2(1f, 0.5f);
        pageRoot.pivot = new Vector2(1f, 0.5f);
        pageRoot.anchoredPosition = new Vector2(-(iconSize + 40f), 0f);
        pageRoot.sizeDelta = pageSize;
        Image bg = pageRoot.gameObject.AddComponent<Image>();
        bg.color = pageColor;
        pageRoot.gameObject.AddComponent<Outline>().effectColor = new Color(0.45f, 0.28f, 0.12f, 0.9f);

        pageTitle = MakeText("Title", pageRoot, "", 44, TextAnchor.MiddleLeft);
        pageTitle.fontStyle = FontStyle.Bold;
        RectTransform tr = pageTitle.rectTransform;
        tr.anchorMin = new Vector2(0f, 1f); tr.anchorMax = new Vector2(1f, 1f); tr.pivot = new Vector2(0.5f, 1f);
        tr.offsetMin = new Vector2(34f, -96f); tr.offsetMax = new Vector2(-110f, -20f);

        Button close = MakeButton("Close", pageRoot, "X", "", out Image closeImg, out _);
        RectTransform cr = closeImg.rectTransform;
        cr.anchorMin = cr.anchorMax = new Vector2(1f, 1f); cr.pivot = new Vector2(1f, 1f);
        cr.anchoredPosition = new Vector2(-20f, -20f); cr.sizeDelta = new Vector2(76f, 76f);
        close.onClick.AddListener(() => { GameAudio.Play(GameSfx.UiClick); Close(); });

        pageBody = MakeRect("Body", pageRoot);
        pageBody.anchorMin = Vector2.zero; pageBody.anchorMax = Vector2.one;
        pageBody.offsetMin = new Vector2(34f, 30f); pageBody.offsetMax = new Vector2(-34f, -116f);
        VerticalLayoutGroup bv = pageBody.gameObject.AddComponent<VerticalLayoutGroup>();
        bv.spacing = 18f;
        bv.childControlWidth = bv.childControlHeight = true;
        bv.childForceExpandWidth = true; bv.childForceExpandHeight = false;
    }

    private Button MakeButton(string name, Transform parent, string glyph, string caption, out Image image, out Text glyphText)
    {
        RectTransform r = MakeRect(name + "Button", parent);
        r.sizeDelta = new Vector2(iconSize, iconSize);
        image = r.gameObject.AddComponent<Image>();
        image.color = iconColor;
        r.gameObject.AddComponent<Outline>().effectColor = new Color(0.45f, 0.28f, 0.12f, 0.9f);
        Button b = r.gameObject.AddComponent<Button>();

        glyphText = MakeText("Glyph", r, glyph, string.IsNullOrEmpty(caption) ? 40 : 46, TextAnchor.MiddleCenter);
        glyphText.raycastTarget = false;
        RectTransform g = glyphText.rectTransform;
        g.anchorMin = new Vector2(0f, string.IsNullOrEmpty(caption) ? 0f : 0.3f); g.anchorMax = Vector2.one;
        g.offsetMin = g.offsetMax = Vector2.zero;

        if (!string.IsNullOrEmpty(caption))
        {
            Text c = MakeText("Caption", r, caption, 21, TextAnchor.MiddleCenter);
            c.raycastTarget = false;
            RectTransform cr = c.rectTransform;
            cr.anchorMin = Vector2.zero; cr.anchorMax = new Vector2(1f, 0.34f);
            cr.offsetMin = new Vector2(2f, 4f); cr.offsetMax = new Vector2(-2f, 0f);
        }
        return b;
    }

    private Text MakeText(string name, Transform parent, string text, int size, TextAnchor anchor)
    {
        RectTransform r = MakeRect(name, parent);
        Text t = r.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.alignment = anchor;
        t.color = inkColor;
        t.supportRichText = true;
        t.raycastTarget = false;
        return t;
    }

    private static RectTransform MakeRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }
}
