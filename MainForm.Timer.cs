namespace Nightcap;

sealed partial class MainForm
{
    static readonly (PowerAction Action, string Glyph)[] TileDefs =
    [
        (PowerAction.Shutdown, ""),
        (PowerAction.Restart, ""),
        (PowerAction.Sleep, ""),
        (PowerAction.Hibernate, ""),
        (PowerAction.LogOff, ""),
    ];
    static readonly int[] Chips = [15, 30, 60, 120];

    // --- timer page
    readonly System.Windows.Forms.Timer hintTimer = new() { Interval = 1000 };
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
        var target = useAt ? ScheduleTime.At(AtTarget()) : ScheduleTime.After(TimeSpan.FromMinutes(numMinutes.Value));
        bool force = tglForce.Enabled && tglForce.Checked;

        settings.Action = action;
        settings.Minutes = numMinutes.Value;
        settings.UseAt = useAt;
        settings.AtTime = $"{numHour.Value:00}:{numMinute.Value:00}";
        settings.Force = force;
        settings.Save();

        schedule(action, target, force);
    }

    void UpdateState()
    {
        if (scheduler.Target is { } t)
        {
            lblCountdown.Text = Fmt.Remaining(scheduler.Remaining);
            lblTarget.Text = $"{L.ActionName(scheduler.PendingAction, scheduler.Force)}: {Fmt.When(t)}";
        }
        else
        {
            lblCountdown.Text = L.T("Form.Idle");
            lblTarget.Text = L.T("Form.IdleHint");
        }
        btnStart.Text = L.T(scheduler.IsActive ? "Form.Reschedule" : "Form.Start");
        btnPostpone.Enabled = btnCancel.Enabled = scheduler.IsActive;
    }
}
