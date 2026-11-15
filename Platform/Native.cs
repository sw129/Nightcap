using System.Runtime.InteropServices;

namespace Nightcap;

static class Native
{
    const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    const int DWMWA_CAPTION_COLOR = 35;
    const int DWMWA_TEXT_COLOR = 36;

    public const int CornerRound = 2;
    public const int CornerRoundSmall = 3;

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    [DllImport("kernel32.dll")]
    public static extern uint SetThreadExecutionState(uint flags);

    static void Set(IntPtr hwnd, int attr, int value) =>
        _ = DwmSetWindowAttribute(hwnd, attr, ref value, sizeof(int)); // fails silently on older Windows

    static int ColorRef(Color c) => c.R | (c.G << 8) | (c.B << 16);

    /// <summary>Dark/light title bar matching the window background, rounded corners (Windows 11).</summary>
    public static void ApplyWindowTheme(Form form)
    {
        if (!form.IsHandleCreated) return;
        Set(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, Theme.IsDark ? 1 : 0);
        Set(form.Handle, DWMWA_WINDOW_CORNER_PREFERENCE, CornerRound);
        Set(form.Handle, DWMWA_CAPTION_COLOR, ColorRef(Theme.Bg));
        Set(form.Handle, DWMWA_TEXT_COLOR, ColorRef(Theme.Fg));
    }

    public static void SetCorners(IntPtr hwnd, int preference) =>
        Set(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, preference);
}
