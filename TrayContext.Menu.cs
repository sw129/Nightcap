namespace Nightcap;

sealed partial class TrayContext
{
    void BuildMenu()
    {
        var menu = Menu;
        var old = menu.Items.Cast<ToolStripItem>().ToList();
        menu.Items.Clear();
        old.ForEach(i => i.Dispose());

        bool active = scheduler.IsActive;
        statusItem = new ToolStripMenuItem { Enabled = false };

        var schedule = new ToolStripMenuItem(L.T("Menu.Schedule"), null, (_, _) => ShowMain())
        {
            Font = new Font(menu.Font, FontStyle.Bold),
        };

        var quick = new ToolStripMenuItem(L.F("Menu.Quick", L.ActionName(settings.Action)));
        foreach (var m in QuickMinutes)
            quick.DropDownItems.Add(Fmt.Duration(m), null,
                (_, _) => Schedule(settings.Action, ScheduleTime.After(TimeSpan.FromMinutes(m)), false));

        var postpone = new ToolStripMenuItem(L.T("Form.Postpone"), null, (_, _) => scheduler.Postpone(PostponeStep))
        {
            Enabled = active,
        };
        var cancel = new ToolStripMenuItem(L.T("Menu.Cancel"), null, (_, _) => scheduler.Cancel())
        {
            Enabled = active,
        };

        var awake = new ToolStripMenuItem(L.T("Menu.KeepAwake"), null,
            (_, _) => KeepAwake.Set(!KeepAwake.Enabled, KeepAwake.Display)) { Enabled = !dryRun, Checked = KeepAwake.Enabled };
        var settingsItem = new ToolStripMenuItem(L.T("Menu.Settings"), null, (_, _) => ShowMain(page: 1));

        var lang = new ToolStripMenuItem(L.T("Menu.Language"));
        lang.DropDownItems.Add(new ToolStripMenuItem("Русский", null, (_, _) => L.Set(Lang.Ru)) { Checked = L.Current == Lang.Ru });
        lang.DropDownItems.Add(new ToolStripMenuItem("English", null, (_, _) => L.Set(Lang.En)) { Checked = L.Current == Lang.En });

        var exit = new ToolStripMenuItem(L.T("Menu.Exit"), null, (_, _) => Exit());

        menu.Items.AddRange([
            statusItem, new ToolStripSeparator(),
            schedule, quick, postpone, cancel, new ToolStripSeparator(),
            awake, new ToolStripSeparator(),
            settingsItem, lang, new ToolStripSeparator(),
            exit,
        ]);
        if (dryRun) menu.Items.Insert(0, new ToolStripMenuItem(L.T("TestMode")) { Enabled = false });
        MenuRenderer.Style(menu);
        UpdateStatus();
    }
}
