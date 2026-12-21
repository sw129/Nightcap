namespace Nightcap;

/// <summary>Prevents idle sleep (and optionally display off) while the app is running.</summary>
static class KeepAwake
{
    const uint ES_CONTINUOUS = 0x80000000;
    const uint ES_SYSTEM_REQUIRED = 0x00000001;
    const uint ES_DISPLAY_REQUIRED = 0x00000002;

    public static bool Enabled { get; private set; }
    public static bool Display { get; private set; }

    public static event Action? Changed;

    /// <summary>Must be called on the UI thread: the request lives as long as the calling thread.</summary>
    public static void Set(bool enabled, bool display)
    {
        uint flags = ES_CONTINUOUS;
        if (enabled)
        {
            flags |= ES_SYSTEM_REQUIRED;
            if (display) flags |= ES_DISPLAY_REQUIRED;
        }
        if (Native.SetThreadExecutionState(flags) == 0)
        {
            MessageBox.Show(L.T("Error.Awake"), "Nightcap", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        Enabled = enabled;
        Display = display;
        Changed?.Invoke();
    }
}
