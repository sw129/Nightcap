namespace Nightcap;

/// <summary>Application root: tray icon, menu, and wiring between scheduler and windows.</summary>
sealed partial class TrayContext : ApplicationContext
{
    static readonly int[] QuickMinutes = [15, 30, 60, 120];
    public static readonly TimeSpan PostponeStep = TimeSpan.FromMinutes(15);

    readonly bool dryRun;
    readonly Settings settings;
    readonly Scheduler scheduler = new(TimeProvider.System);
    readonly System.Windows.Forms.Timer timer = new() { Interval = 1000 };
    readonly NotifyIcon tray;
    readonly Icon idleIcon, activeIcon;
    readonly Control invoker = new();
    readonly RegisteredWaitHandle showWait;

    MainForm? mainForm;
    WarningForm? warningForm;
    ToolStripMenuItem? statusItem;

    internal ContextMenuStrip Menu => tray.ContextMenuStrip!;

    public TrayContext(EventWaitHandle showEvent, bool dryRun, bool startHidden, Settings settings)
    {
        this.dryRun = dryRun;
        this.settings = settings;
        settings.IsTemporary = dryRun;
        L.Set(settings.Language ?? L.FromSystem());

        _ = invoker.Handle; // bind to the UI thread for cross-thread calls
        Theme.Init(settings.Theme, Theme.Parse(settings.Accent));
        if (!dryRun) KeepAwake.Set(settings.KeepAwake, settings.KeepDisplayOn);
        timer.Tick += (_, _) => scheduler.Poll();
        ToolStripManager.Renderer = new MenuRenderer();
        (idleIcon, activeIcon) = Icons.CreateTrayIcons();

        tray = new NotifyIcon { Icon = idleIcon, Text = "Nightcap", ContextMenuStrip = new ContextMenuStrip { Font = Gfx.Ui(10f) } };
        tray.ContextMenuStrip.Opening += (_, e) => { BuildMenu(); e.Cancel = false; };
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) ShowMain(); };
        BuildMenu();
        tray.Visible = true;

        scheduler.StateChanged += OnStateChanged;
        scheduler.Tick += UpdateStatus;
        scheduler.Warning += OnWarning;
        scheduler.Due += OnDue;
        scheduler.Missed += OnMissed;
        L.Changed += OnLanguageChanged;
        Theme.Changed += OnThemeChanged;
        KeepAwake.Changed += OnKeepAwakeChanged;

        // A second launch of the exe signals this event.
        showWait = ThreadPool.RegisterWaitForSingleObject(
            showEvent, (_, _) => invoker.BeginInvoke(ShowMain), null, Timeout.Infinite, false);

        if (!startHidden) ShowMain();
    }

    public void Schedule(PowerAction action, ScheduleTime target, bool force)
    {
        scheduler.Start(action, target, force);
        tray.ShowBalloonTip(3000, L.AppName(dryRun),
            L.F("Balloon.Scheduled", L.ActionName(action, scheduler.Force), Fmt.When(scheduler.Target!.Value)), ToolTipIcon.Info);
    }

    void ShowMain() => ShowMain(page: -1);

    void ShowMain(int page)
    {
        if (mainForm is null || mainForm.IsDisposed)
            mainForm = new MainForm(scheduler, settings, Schedule);
        if (page >= 0) mainForm.ShowPage(page);
        mainForm.Show();
        if (mainForm.WindowState == FormWindowState.Minimized)
            mainForm.WindowState = FormWindowState.Normal;
        mainForm.Activate();
    }

    void UpdateStatus()
    {
        if (scheduler.Target is { } t)
        {
            string name = L.ActionName(scheduler.PendingAction, scheduler.Force);
            string left = Fmt.Remaining(scheduler.Remaining);
            if (statusItem is not null)
                statusItem.Text = L.F("Status.Active", name, t.ToString("HH:mm"), left);
            SetTip(L.AppName(dryRun) + ": " + L.F("Tip.Active", name, left));
        }
        else
        {
            if (statusItem is not null) statusItem.Text = L.T("Status.Idle");
            SetTip(L.AppName(dryRun));
        }
    }

    void SetTip(string tip)
    {
        if (KeepAwake.Enabled) tip += Environment.NewLine + L.T("Tip.Awake");
        tray.Text = tip.Length > 127 ? tip[..127] : tip;
    }

    void OnThemeChanged()
    {
        settings.Theme = Theme.Mode;
        settings.Accent = Theme.CustomAccent is { } c ? Theme.ToHex(c) : null;
        settings.Save();
    }

    void OnKeepAwakeChanged()
    {
        settings.KeepAwake = KeepAwake.Enabled;
        settings.KeepDisplayOn = KeepAwake.Display;
        settings.Save();
        UpdateStatus();
    }

    void OnStateChanged()
    {
        timer.Enabled = scheduler.IsActive;
        tray.Icon = scheduler.IsActive ? activeIcon : idleIcon;
        UpdateStatus();
    }

    void OnWarning(int minutes)
    {
        if (warningForm is null || warningForm.IsDisposed)
        {
            warningForm = new WarningForm(scheduler, dryRun);
            warningForm.FormClosed += (_, _) => warningForm = null;
            warningForm.Show();
        }
    }

    void OnDue(PowerAction action, bool force)
    {
        warningForm?.Close();
        if (dryRun)
        {
            MessageBox.Show(L.F("DryRun", L.ActionName(action), PowerActions.Describe(action, force)),
                "Nightcap", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!PowerActions.Execute(action, force))
        {
            MessageBox.Show(L.F("Error.Failed", L.ActionName(action)),
                "Nightcap", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    void OnMissed(PowerAction action) =>
        tray.ShowBalloonTip(5000, "Nightcap", L.F("Balloon.Missed", L.ActionName(action)), ToolTipIcon.Warning);

    void OnLanguageChanged()
    {
        settings.Language = L.Current;
        settings.Save();
        BuildMenu();
    }

    void Exit()
    {
        if (scheduler.IsActive &&
            MessageBox.Show(L.T("Confirm.Exit"), "Nightcap", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        ExitThread();
    }

    protected override void ExitThreadCore()
    {
        tray.Visible = false;
        scheduler.Cancel();
        warningForm?.Close();
        mainForm?.Dispose();
        base.ExitThreadCore();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            L.Changed -= OnLanguageChanged;
            Theme.Changed -= OnThemeChanged;
            KeepAwake.Changed -= OnKeepAwakeChanged;
            showWait.Unregister(null);
            timer.Dispose();
            tray.Dispose();
            idleIcon.Dispose();
            activeIcon.Dispose();
            invoker.Dispose();
        }
        base.Dispose(disposing);
    }
}
