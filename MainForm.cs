namespace Nightcap;

/// <summary>Main window with two tabs: Timer and Settings. Closing it hides it to the tray.</summary>
sealed class MainForm : Form
{
    const int ContentWidth = 520;               // logical px (96 dpi)
    const int InnerWidth = ContentWidth - 32;   // minus card padding

    static readonly (PowerAction Action, string Glyph)[] TileDefs =
    [
        (PowerAction.Shutdown, ""),
        (PowerAction.Restart, ""),
        (PowerAction.Sleep, ""),
        (PowerAction.Hibernate, ""),
        (PowerAction.LogOff, ""),
    ];
    static readonly int[] Chips = [15, 30, 60, 120];

    readonly Scheduler scheduler;
    readonly Settings settings;
    readonly Action<PowerAction, DateTime, bool> schedule;
    readonly ToolTip tips = new();

    readonly Segmented tabs = new() { Pivot = true };
    readonly FlowLayoutPanel timerPage = Stack(), settingsPage = Stack();

    // --- timer page
    readonly SectionLabel secAction = new(), secWhen = new();
    readonly ActionTile[] tiles;
    readonly Segmented mode = new() { Margin = new Padding(0, 0, 0, 12) };
    readonly FlowLayoutPanel inPanel = Row(), atPanel = Row();
    readonly NumberBox numMinutes = new() { Minimum = 1, Maximum = 24 * 60, Step = 5, Width = 110 };
    readonly Label lblMinutes = new() { AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(6, 0, 16, 0) };
    readonly FluentButton[] chipButtons;
    readonly NumberBox numHour = new() { Minimum = 0, Maximum = 23, Wrap = true, Format = "00", Width = 76 };
    readonly NumberBox numMinute = new() { Minimum = 0, Maximum = 59, Wrap = true, Format = "00", Width = 76 };
    readonly Caption lblAtHint = new() { Anchor = AnchorStyles.Left, Margin = new Padding(14, 0, 0, 0) };
    readonly Label lblForce = Title();
    readonly Caption lblForceHint = Hint();
    readonly ToggleSwitch tglForce = new() { Anchor = AnchorStyles.Right };
    readonly Label lblCountdown = new() { AutoSize = true, Margin = Padding.Empty, Font = Gfx.Semibold(24f) };
    readonly Caption lblTarget = new() { Margin = new Padding(2, 0, 0, 0) };
    readonly FluentButton btnStart = new() { Accent = true, Glyph = "", MinWidth = 120 };
    readonly FluentButton btnPostpone = new(), btnCancel = new();

    // --- settings page
    readonly SectionLabel secPower = new(), secAppearance = new();
    readonly Label lblAwake = Title(), lblDisplay = Title(), lblAutostart = Title(), lblTheme = Title(), lblAccent = Title(), lblLanguage = Title();
    readonly Caption lblAwakeHint = Hint(), lblDisplayHint = Hint(), lblAutostartHint = Hint(), lblThemeHint = Hint(), lblAccentHint = Hint();
    readonly ToggleSwitch tglAwake = new(), tglDisplay = new(), tglAutostart = new();
    readonly Segmented themeSeg = new(), langSeg = new();
    readonly Swatch systemSwatch = new(), customSwatch = new() { Glyph = "" };
    readonly List<Swatch> presetSwatches = [];
    readonly Caption lblVersion = new() { Margin = new Padding(2, 10, 0, 0) };

    bool syncing;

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

    public MainForm(Scheduler scheduler, Settings settings, Action<PowerAction, DateTime, bool> schedule)
    {
        this.scheduler = scheduler;
        this.settings = settings;
        this.schedule = schedule;

        SuspendLayout();
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        Font = Gfx.Ui(10f);
        Text = "Nightcap";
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

    // ---------- building ----------

    void BuildTimerPage()
    {
        var tileRow = Row();
        tileRow.Controls.AddRange(tiles);

        inPanel.Controls.Add(numMinutes);
        inPanel.Controls.Add(lblMinutes);
        inPanel.Controls.AddRange(chipButtons);

        atPanel.Controls.Add(numHour);
        atPanel.Controls.Add(new Label { Text = ":", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(4, 0, 4, 0) });
        atPanel.Controls.Add(numMinute);
        atPanel.Controls.Add(lblAtHint);

        var forceGrid = SettingGrid(null, lblForce, lblForceHint, tglForce);
        forceGrid.Margin = new Padding(0, 14, 0, 0);

        var when = Stack();
        when.Controls.AddRange([mode, inPanel, atPanel, forceGrid]);

        var buttons = Row();
        buttons.Margin = new Padding(0, 14, 0, 2);
        buttons.Controls.AddRange([btnStart, btnPostpone, btnCancel]);
        var status = Stack();
        status.Controls.AddRange([lblCountdown, lblTarget, buttons]);

        var statusCard = NewCard(status);
        statusCard.Margin = new Padding(0, 14, 0, 0);
        timerPage.Controls.AddRange([secAction, NewCard(tileRow), secWhen, NewCard(when), statusCard]);
    }

    void BuildSettingsPage()
    {
        // Accent: header row + swatches underneath.
        var swatches = Row();
        swatches.Controls.Add(systemSwatch);
        foreach (var c in Theme.Presets)
        {
            var sw = new Swatch { Color = c };
            tips.SetToolTip(sw, Theme.ToHex(c));
            presetSwatches.Add(sw);
            swatches.Controls.Add(sw);
        }
        swatches.Controls.Add(customSwatch);
        var accentGrid = SettingGrid("", lblAccent, lblAccentHint, new Label { AutoSize = true, Text = "" });
        accentGrid.RowCount = 2;
        swatches.Margin = new Padding(0, 10, 0, 0);
        accentGrid.Controls.Add(swatches, 1, 1);
        accentGrid.SetColumnSpan(swatches, 2);

        settingsPage.Controls.AddRange([
            secPower,
            NewCard(SettingGrid("", lblAwake, lblAwakeHint, tglAwake)),
            NewCard(SettingGrid("", lblDisplay, lblDisplayHint, tglDisplay)),
            NewCard(SettingGrid("", lblAutostart, lblAutostartHint, tglAutostart)),
            secAppearance,
            NewCard(SettingGrid("", lblTheme, lblThemeHint, themeSeg)),
            NewCard(accentGrid),
            NewCard(SettingGrid("", lblLanguage, null, langSeg)),
            lblVersion,
        ]);
        lblVersion.Text = L.F("Set.Version", Application.ProductVersion.Split('+')[0]);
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

        tglAwake.CheckedChanged += (_, _) => { if (!syncing) KeepAwake.Set(tglAwake.Checked, tglDisplay.Checked); };
        tglDisplay.CheckedChanged += (_, _) => { if (!syncing) KeepAwake.Set(tglAwake.Checked, tglDisplay.Checked); };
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

    PowerAction SelectedAction => (PowerAction)(tiles.FirstOrDefault(t => t.Checked)?.Tag ?? PowerAction.Shutdown);

    void UpdateModeVisibility()
    {
        inPanel.Visible = mode.SelectedIndex == 0;
        atPanel.Visible = mode.SelectedIndex == 1;
    }

    void UpdateForceEnabled() => tglForce.Enabled = PowerActions.SupportsForce(SelectedAction);

    DateTime AtTarget()
    {
        var target = DateTime.Today + new TimeSpan(numHour.Value, numMinute.Value, 0);
        return target <= DateTime.Now ? target.AddDays(1) : target; // already passed today → tomorrow
    }

    void UpdateAtHint() => lblAtHint.Text = L.F("Form.AtHint", Fmt.When(AtTarget()));

    void Start()
    {
        var action = SelectedAction;
        bool useAt = mode.SelectedIndex == 1;
        var target = useAt ? AtTarget() : DateTime.Now.AddMinutes(numMinutes.Value);
        bool force = tglForce.Enabled && tglForce.Checked;

        settings.Action = action;
        settings.Minutes = numMinutes.Value;
        settings.UseAt = useAt;
        settings.AtTime = $"{numHour.Value:00}:{numMinute.Value:00}";
        settings.Force = tglForce.Checked;
        settings.Save();

        schedule(action, target, force);
    }

    void UpdateState()
    {
        if (scheduler.Target is { } t)
        {
            lblCountdown.Text = Fmt.Remaining(scheduler.Remaining);
            lblTarget.Text = $"{L.ActionName(scheduler.PendingAction)}: {Fmt.When(t)}";
        }
        else
        {
            lblCountdown.Text = L.T("Form.Idle");
            lblTarget.Text = L.T("Form.IdleHint");
        }
        btnStart.Text = L.T(scheduler.IsActive ? "Form.Reschedule" : "Form.Start");
        btnPostpone.Enabled = btnCancel.Enabled = scheduler.IsActive;
        UpdateAtHint();
    }

    void SetAutostart(bool on)
    {
        try
        {
            Autostart.Set(on);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            MessageBox.Show(this, L.F("Error.Autostart", ex.Message), "Nightcap", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        SyncSystemToggles();
    }

    void SyncSystemToggles()
    {
        syncing = true;
        tglAwake.Checked = KeepAwake.Enabled;
        tglDisplay.Checked = KeepAwake.Display;
        tglDisplay.Enabled = KeepAwake.Enabled;
        tglAutostart.Checked = Autostart.IsEnabled;
        syncing = false;
    }

    void PickCustomAccent()
    {
        using var dlg = new ColorDialog { FullOpen = true, Color = Theme.CustomAccent ?? Theme.SystemAccentBase() };
        if (dlg.ShowDialog(this) == DialogResult.OK) Theme.Set(Theme.Mode, Color.FromArgb(dlg.Color.R, dlg.Color.G, dlg.Color.B));
    }

    void SyncAppearance()
    {
        syncing = true;
        themeSeg.SelectedIndex = (int)Theme.Mode;
        langSeg.SelectedIndex = (int)L.Current;
        syncing = false;

        systemSwatch.Color = Theme.SystemAccentBase();
        var cur = Theme.CustomAccent;
        systemSwatch.Selected = cur is null;
        bool matched = false;
        foreach (var sw in presetSwatches)
        {
            sw.Selected = cur is { } c && c.ToArgb() == sw.Color.ToArgb();
            matched |= sw.Selected;
        }
        bool custom = cur is not null && !matched;
        customSwatch.Selected = custom;
        customSwatch.Color = custom ? cur!.Value : Color.Empty;
        lblAccentHint.Text = cur is { } a ? Theme.ToHex(a) : L.T("Accent.System");
    }

    void OnThemeChanged()
    {
        SyncAppearance();
        Theme.Apply(this);
    }

    void ApplyLanguage()
    {
        SuspendLayout();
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
            tips.Dispose();
        }
        base.Dispose(disposing);
    }
}
