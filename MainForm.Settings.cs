namespace Nightcap;

sealed partial class MainForm
{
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

    void ChangeKeepAwake()
    {
        KeepAwake.Set(tglAwake.Checked, tglDisplay.Checked);
        SyncSystemToggles();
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
        tglAwake.Enabled = !settings.IsTemporary;
        tglAwake.Checked = KeepAwake.Enabled;
        tglDisplay.Checked = KeepAwake.Display;
        tglDisplay.Enabled = !settings.IsTemporary && KeepAwake.Enabled;
        tglAutostart.Enabled = !settings.IsTemporary;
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
}
