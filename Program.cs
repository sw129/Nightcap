namespace Nightcap;

static class Program
{
    const string MutexName = @"Local\Nightcap.SingleInstance";
    // Keep the shared mutex for the installer. Signal only an instance of the same mode.
    internal static string ShowEventName(bool dryRun) =>
        dryRun ? @"Local\Nightcap.Show.Test" : @"Local\Nightcap.Show.Live";

    internal static bool TryShow(string name)
    {
        if (!EventWaitHandle.TryOpenExisting(name, out var signal)) return false;
        using (signal) return signal.Set();
    }

    /// <summary>
    /// Arguments:
    ///   --tray     start minimized to the tray (for autostart)
    ///   --dry-run  show what would happen instead of performing the action
    /// </summary>
    [STAThread]
    static void Main(string[] args)
    {
        bool Has(string flag) => args.Any(a => a.Equals(flag, StringComparison.OrdinalIgnoreCase));
        bool dryRun = Has("--dry-run");
        string showEventName = ShowEventName(dryRun);
        using var mutex = new Mutex(true, MutexName, out bool isFirst);
        if (!isFirst)
        {
            if (!TryShow(showEventName))
            {
                L.Set(Settings.Load().Language ?? L.FromSystem());
                MessageBox.Show(L.T("ModeConflict"), "Nightcap", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            return;
        }

        using var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, showEventName);

        ApplicationConfiguration.Initialize();
        using var context = new TrayContext(showEvent, dryRun, startHidden: Has("--tray"), Settings.Load());
        Application.Run(context);
    }
}
