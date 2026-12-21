namespace Nightcap;

/// <summary>Small always-on-top notice shown 5 and 1 minutes before the action. Does not steal focus.</summary>
sealed class WarningForm : Form
{
    const int WS_EX_TOPMOST = 0x00000008;

    readonly Scheduler scheduler;
    readonly bool dryRun;
    readonly GlyphLabel icon = new("", 20f) { Margin = new Padding(0, 4, 14, 0) };
    readonly Label lblTitle = new() { AutoSize = true, Margin = Padding.Empty, Font = Gfx.Semibold(14f) };
    readonly Caption lblHint = new() { Margin = new Padding(1, 4, 0, 0), MaximumSize = new Size(320, 0) };
    readonly FluentButton btnPostpone = new() { Accent = true }, btnCancel = new(), btnDismiss = new() { Margin = Padding.Empty };

    public WarningForm(Scheduler scheduler, bool dryRun)
    {
        this.scheduler = scheduler;
        this.dryRun = dryRun;

        SuspendLayout();
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        Font = Gfx.Ui(10f);
        Text = "Nightcap";
        Icon = Icons.App;
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        ShowInTaskbar = false;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.Manual;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(0, 0, 20, 18); // left/top offset is the grid's Location (Form padding ignores undocked children)

        var text = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false,
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty,
        };
        text.Controls.AddRange([lblTitle, lblHint]);

        var buttons = new FlowLayoutPanel
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false,
            Margin = new Padding(0, 16, 0, 0),
        };
        buttons.Controls.AddRange([btnPostpone, btnCancel, btnDismiss]);

        var grid = new TableLayoutPanel
        {
            ColumnCount = 2, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty,
            Location = new Point(20, 16),
        };
        grid.Controls.Add(icon, 0, 0);
        grid.Controls.Add(text, 1, 0);
        grid.Controls.Add(buttons, 0, 1);
        grid.SetColumnSpan(buttons, 2);
        Controls.Add(grid);

        ApplyLanguage();
        Theme.Apply(this);
        icon.ForeColor = Theme.Accent;
        ResumeLayout(true);

        btnPostpone.Click += (_, _) => scheduler.Postpone(TrayContext.PostponeStep);
        btnCancel.Click += (_, _) => scheduler.Cancel();
        btnDismiss.Click += (_, _) => Close();

        scheduler.Tick += UpdateText;
        scheduler.StateChanged += OnStateChanged;
        L.Changed += ApplyLanguage;
        Theme.Changed += OnThemeChanged;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TOPMOST; // topmost without activating
            return cp;
        }
    }

    void ApplyLanguage()
    {
        Text = L.AppName(dryRun);
        btnPostpone.Text = L.T("Form.Postpone");
        btnCancel.Text = L.T("Form.Cancel");
        btnDismiss.Text = L.T("Warn.Dismiss");
        UpdateText();
    }

    void OnThemeChanged()
    {
        Theme.Apply(this);
        icon.ForeColor = Theme.Accent;
    }

    void UpdateText()
    {
        lblHint.Text = L.T(scheduler.Force ? "Warn.Force" : "Warn.Hint");
        lblTitle.Text = L.F("Tip.Active", L.ActionName(scheduler.PendingAction), Fmt.Remaining(scheduler.Remaining));
    }

    void OnStateChanged()
    {
        // Cancelled, fired or postponed far enough: nothing to warn about.
        if (!scheduler.IsActive || scheduler.Remaining > TimeSpan.FromMinutes(5)) Close();
        else UpdateText();
    }

    /// <summary>Top-right corner: the bottom-right is occupied by Windows toast notifications.</summary>
    void PlaceTopRight()
    {
        var wa = Screen.PrimaryScreen?.WorkingArea ?? Screen.GetWorkingArea(this);
        Location = new Point(wa.Right - Width - 16, wa.Top + 16);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Native.ApplyWindowTheme(this);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        PlaceTopRight();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (IsHandleCreated) PlaceTopRight();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        scheduler.Tick -= UpdateText;
        scheduler.StateChanged -= OnStateChanged;
        L.Changed -= ApplyLanguage;
        Theme.Changed -= OnThemeChanged;
        base.OnFormClosed(e);
    }
}
