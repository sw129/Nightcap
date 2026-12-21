using System.Drawing.Imaging;

namespace Nightcap.Tests;

/// <summary>Render the app controls only. Never capture the desktop or schedule a system action.</summary>
static class Screenshots
{
    public static void Save()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        using var signal = new EventWaitHandle(false, EventResetMode.AutoReset);
        using var context = new TrayContext(signal, dryRun: true, startHidden: true, new Settings());
        var menu = context.Menu;
        foreach (var language in new[] { Lang.Ru, Lang.En })
        {
            L.Set(language);
            string dir = Path.Combine("docs", language.ToString().ToLowerInvariant());
            Directory.CreateDirectory(dir);
            void Render(Control control, string name)
            {
                control.PerformLayout();
                using var image = new Bitmap(control.Width, control.Height);
                control.DrawToBitmap(image, control.ClientRectangle);
                image.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
            }

            var scheduler = new Scheduler(new TestClock());
            Theme.Set(ThemeMode.Light, Color.FromArgb(0, 103, 192));
            using var main = new MainForm(scheduler, new Settings(), scheduler.Start)
            {
                FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, Opacity = 0
            };
            main.Show();
            Render(main, "light");
            Theme.Set(ThemeMode.Dark, Color.FromArgb(0, 103, 192));
            Render(main, "dark");
            scheduler.Start(PowerAction.Shutdown, ScheduleTime.After(TimeSpan.FromSeconds(55)), true);
            using var warning = new WarningForm(scheduler, true) { FormBorderStyle = FormBorderStyle.None, Opacity = 0 };
            warning.Show();
            Render(warning, "warning");
            warning.Close();
            menu.Opacity = 0;
            menu.Show(Point.Empty);
            Render(menu, "tray");
            menu.Close();
        }
    }
}
