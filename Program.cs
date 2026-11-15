namespace Nightcap;

static class Program
{
    const string MutexName = @"Local\Nightcap.SingleInstance";
    const string ShowEventName = @"Local\Nightcap.Show";

    /// <summary>
    /// Arguments:
    ///   --tray     start minimized to the tray (for autostart)
    ///   --dry-run  show what would happen instead of performing the action
    /// </summary>
    [STAThread]
    static void Main(string[] args)
    {
        using var mutex = new Mutex(true, MutexName, out bool isFirst);
        if (!isFirst)
        {
            // Already running: ask the existing instance to show its window.
            try
            {
                using var ev = EventWaitHandle.OpenExisting(ShowEventName);
                ev.Set();
            }
            catch (WaitHandleCannotBeOpenedException) { }
            return;
        }

        using var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);

        bool Has(string flag) => args.Any(a => a.Equals(flag, StringComparison.OrdinalIgnoreCase));

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayContext(showEvent, dryRun: Has("--dry-run"), startHidden: Has("--tray")));
    }
}
