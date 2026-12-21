namespace Nightcap;

/// <summary>Main window with two tabs: Timer and Settings. Closing it hides it to the tray.</summary>
sealed partial class MainForm : Form
{
    const int ContentWidth = 520;               // logical px (96 dpi)
    const int InnerWidth = ContentWidth - 32;   // minus card padding

    readonly Scheduler scheduler;
    readonly Settings settings;
    readonly Action<PowerAction, ScheduleTime, bool> schedule;
    readonly ToolTip tips = new();

    readonly Segmented tabs = new() { Pivot = true };
    readonly FlowLayoutPanel timerPage = Stack(), settingsPage = Stack();

    static FlowLayoutPanel Stack() => new()
    {
        FlowDirection = FlowDirection.TopDown, WrapContents = false,
        AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty, Padding = Padding.Empty,
    };
    static FlowLayoutPanel Row() => new()
    {
        FlowDirection = FlowDirection.LeftToRight, WrapContents = false,
        AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty, Padding = Padding.Empty,
    };
    static Label Title() => new() { AutoSize = true, Margin = Padding.Empty };
    static Caption Hint() => new() { MaximumSize = new Size(300, 0) };

    static Card NewCard(Control content)
    {
        var card = new Card { MinimumSize = new Size(ContentWidth, 0), MaximumSize = new Size(ContentWidth, 0) };
        card.Controls.Add(content);
        return card;
    }

    static TableLayoutPanel Grid() => new()
    {
        ColumnCount = 3, RowCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
        MinimumSize = new Size(InnerWidth, 40), MaximumSize = new Size(InnerWidth, 0), Margin = Padding.Empty,
        ColumnStyles = { new ColumnStyle(SizeType.AutoSize), new ColumnStyle(SizeType.Percent, 100), new ColumnStyle(SizeType.AutoSize) },
    };

    /// <summary>Settings-style row: [icon] title / hint ............ [control]</summary>
    static TableLayoutPanel SettingGrid(string? glyph, Label title, Caption? hint, Control right)
    {
        var grid = Grid();
        var text = Stack();
        text.Anchor = AnchorStyles.Left;
        text.Controls.Add(title);
        if (hint is not null) text.Controls.Add(hint);
        if (glyph is not null)
            grid.Controls.Add(new GlyphLabel(glyph) { Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 14, 0) }, 0, 0);
        grid.Controls.Add(text, 1, 0);
        right.Anchor = AnchorStyles.Right;
        grid.Controls.Add(right, 2, 0);
        return grid;
    }

    public MainForm(Scheduler scheduler, Settings settings, Action<PowerAction, ScheduleTime, bool> schedule)
    {
        this.scheduler = scheduler;
        this.settings = settings;
        this.schedule = schedule;

        SuspendLayout();
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        Font = Gfx.Ui(10f);
        hintTimer.Tick += (_, _) => UpdateAtHint();
        Activated += (_, _) => UpdateAtHint();
        VisibleChanged += (_, _) =>
        {
            hintTimer.Enabled = Visible;
            if (Visible) UpdateAtHint();
        };
        Icon = Icons.App;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        tiles = TileDefs.Select(d => new ActionTile { Glyph = d.Glyph, Tag = d.Action }).ToArray();
        tiles[^1].Margin = Padding.Empty;
        chipButtons = Chips.Select(m => new FluentButton { MinWidth = 56, Tag = m, Margin = new Padding(0, 0, 6, 0) }).ToArray();

        BuildTimerPage();
        BuildSettingsPage();
        Controls.AddRange([tabs, timerPage, settingsPage]);

        LoadValues();
        ApplyLanguage();
        WireEvents();
        tabs.SelectedIndex = 0;
        settingsPage.Visible = false;
        Theme.Apply(this);
        ResumeLayout(true);

        scheduler.Tick += UpdateState;
        scheduler.StateChanged += UpdateState;
        L.Changed += ApplyLanguage;
        Theme.Changed += OnThemeChanged;
        KeepAwake.Changed += SyncSystemToggles;
    }

    void LoadValues()
    {
        int idx = Array.FindIndex(tiles, t => (PowerAction)t.Tag! == settings.Action);
        tiles[Math.Max(0, idx)].Checked = true;
        numMinutes.Value = settings.Minutes;
        var at = TimeSpan.TryParse(settings.AtTime, out var t) && t < TimeSpan.FromDays(1) ? t : new TimeSpan(23, 30, 0);
        numHour.Value = at.Hours;
        numMinute.Value = at.Minutes;
        mode.SelectedIndex = settings.UseAt ? 1 : 0;
        tglForce.Checked = settings.Force;
        SyncSystemToggles();
        UpdateModeVisibility();
        UpdateForceEnabled();
    }

    void WireEvents()
    {
        tabs.SelectedIndexChanged += (_, _) => ShowPage(tabs.SelectedIndex);
        foreach (var t in tiles) t.CheckedChanged += (_, _) => UpdateForceEnabled();
        mode.SelectedIndexChanged += (_, _) => { UpdateModeVisibility(); Relayout(); };
        foreach (var c in chipButtons) c.Click += (_, _) => numMinutes.Value = (int)c.Tag!;
        numHour.ValueChanged += (_, _) => UpdateAtHint();
        numMinute.ValueChanged += (_, _) => UpdateAtHint();
        btnStart.Click += (_, _) => Start();
        btnPostpone.Click += (_, _) => scheduler.Postpone(TrayContext.PostponeStep);
        btnCancel.Click += (_, _) => scheduler.Cancel();

        tglAwake.CheckedChanged += (_, _) => { if (!syncing) ChangeKeepAwake(); };
        tglDisplay.CheckedChanged += (_, _) => { if (!syncing) ChangeKeepAwake(); };
        tglAutostart.CheckedChanged += (_, _) => { if (!syncing) SetAutostart(tglAutostart.Checked); };
        themeSeg.SelectedIndexChanged += (_, _) => { if (!syncing) Theme.Set((ThemeMode)themeSeg.SelectedIndex, Theme.CustomAccent); };
        langSeg.SelectedIndexChanged += (_, _) => { if (!syncing) L.Set((Lang)langSeg.SelectedIndex); };

        systemSwatch.Click += (_, _) => Theme.Set(Theme.Mode, null);
        foreach (var sw in presetSwatches) sw.Click += (_, _) => Theme.Set(Theme.Mode, sw.Color);
        customSwatch.Click += (_, _) => PickCustomAccent();
    }

    // ---------- behavior ----------

    public void ShowPage(int index)
    {
        tabs.SelectedIndex = index;
        timerPage.Visible = index == 0;
        settingsPage.Visible = index == 1;
    }

    void ApplyLanguage()
    {
        SuspendLayout();
        Text = L.AppName(settings.IsTemporary);
        tabs.Items = [L.T("Tab.Timer"), L.T("Tab.Settings")];
        secAction.Text = L.T("Section.Action");
        secWhen.Text = L.T("Section.When");
        for (int i = 0; i < tiles.Length; i++) tiles[i].Text = L.ActionName(TileDefs[i].Action);
        mode.Items = [L.T("Mode.In"), L.T("Mode.At")];
        lblMinutes.Text = L.T("Form.Minutes");
        foreach (var c in chipButtons) c.Text = Fmt.Duration((int)c.Tag!);
        lblForce.Text = L.T("Form.Force");
        lblForceHint.Text = L.T("Form.ForceHint");
        btnPostpone.Text = L.T("Form.Postpone");
        btnCancel.Text = L.T("Form.Cancel");

        secPower.Text = L.T("Section.Power");
        secAppearance.Text = L.T("Section.Appearance");
        lblAwake.Text = L.T("Set.KeepAwake");
        lblAwakeHint.Text = L.T("Set.KeepAwakeHint");
        lblDisplay.Text = L.T("Set.KeepDisplay");
        lblDisplayHint.Text = L.T("Set.KeepDisplayHint");
        lblAutostart.Text = L.T("Set.Autostart");
        lblAutostartHint.Text = L.T("Set.AutostartHint");
        lblTheme.Text = L.T("Set.Theme");
        lblThemeHint.Text = L.T("Set.ThemeHint");
        themeSeg.Items = [L.T("Theme.System"), L.T("Theme.Light"), L.T("Theme.Dark")];
        lblAccent.Text = L.T("Set.Accent");
        lblLanguage.Text = L.T("Set.Language");
        langSeg.Items = ["Русский", "English"];
        tips.SetToolTip(systemSwatch, L.T("Accent.System"));
        tips.SetToolTip(customSwatch, L.T("Accent.Custom"));

        SyncAppearance();
        UpdateAtHint();
        UpdateState();
        ResumeLayout(true);
        Relayout();
    }

    /// <summary>Window size = the larger of the two pages, so switching tabs does not resize it.</summary>
    void Relayout()
    {
        if (tiles is null) return;
        float s = DeviceDpi / 96f;
        int pad = (int)(20 * s);
        tabs.Location = new Point(pad - (int)(6 * s), (int)(6 * s));
        int top = tabs.Bottom;
        timerPage.Location = settingsPage.Location = new Point(pad, top);
        var a = timerPage.GetPreferredSize(Size.Empty);
        var b = settingsPage.GetPreferredSize(Size.Empty);
        ClientSize = new Size(Math.Max(a.Width, b.Width) + pad * 2, top + Math.Max(a.Height, b.Height) + pad);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Relayout();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        Relayout();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Native.ApplyWindowTheme(this);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            scheduler.Tick -= UpdateState;
            scheduler.StateChanged -= UpdateState;
            L.Changed -= ApplyLanguage;
            Theme.Changed -= OnThemeChanged;
            KeepAwake.Changed -= SyncSystemToggles;
            hintTimer.Dispose();
            tips.Dispose();
        }
        base.Dispose(disposing);
    }
}
