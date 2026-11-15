using System.Globalization;
using System.Security;
using Microsoft.Win32;

namespace Nightcap;

public enum ThemeMode { System, Light, Dark }

/// <summary>Windows 11 style palette (light/dark) with a configurable accent color.</summary>
static class Theme
{
    public static readonly Color[] Presets =
    [
        Parse("#0078D4")!.Value, Parse("#0063B1")!.Value, Parse("#8764B8")!.Value, Parse("#E3008C")!.Value,
        Parse("#E81123")!.Value, Parse("#F7630C")!.Value, Parse("#FFB900")!.Value, Parse("#10893E")!.Value,
        Parse("#00B7C3")!.Value, Parse("#69797E")!.Value,
    ];

    public static ThemeMode Mode { get; private set; }
    /// <summary>null = use the Windows accent color.</summary>
    public static Color? CustomAccent { get; private set; }
    public static bool IsDark { get; private set; }

    public static event Action? Changed;

    public static Color Bg, CardBg, CardBorder, MenuBg,
        Fg, FgSecondary, FgDisabled,
        ControlFill, ControlFillHover, ControlFillPressed, ControlBorder, ControlStrong, InputFocused,
        SubtleHover, Divider,
        Accent, AccentHover, AccentPressed, AccentSubtle, OnAccent, AccentDisabled, OnAccentDisabled;

    static bool listening;

    /// <summary>Call on the UI thread (system change notifications are marshalled to it).</summary>
    public static void Init(ThemeMode mode, Color? accent)
    {
        Mode = mode;
        CustomAccent = accent;
        Recompute();
        if (!listening)
        {
            listening = true;
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        }
    }

    public static void Set(ThemeMode mode, Color? accent)
    {
        Mode = mode;
        CustomAccent = accent;
        Recompute();
        Changed?.Invoke();
    }

    static void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color or UserPreferenceCategory.VisualStyle
            && (Mode == ThemeMode.System || CustomAccent is null))
        {
            Recompute();
            Changed?.Invoke();
        }
    }

    static void Recompute()
    {
        IsDark = Mode == ThemeMode.Dark || (Mode == ThemeMode.System && SystemUsesDark());
        if (IsDark)
        {
            Bg = Rgb(0x202020); CardBg = Rgb(0x2B2B2B); CardBorder = Rgb(0x1D1D1D); MenuBg = Rgb(0x2C2C2C);
            Fg = Rgb(0xFFFFFF); FgSecondary = Rgb(0xC5C5C5); FgDisabled = Rgb(0x7A7A7A);
            ControlFill = Rgb(0x373737); ControlFillHover = Rgb(0x3D3D3D); ControlFillPressed = Rgb(0x323232);
            ControlBorder = Rgb(0x454545); ControlStrong = Rgb(0x9E9E9E); InputFocused = Rgb(0x1F1F1F);
            SubtleHover = Rgb(0x3A3A3A); Divider = Rgb(0x3A3A3A);
            AccentDisabled = Rgb(0x434343); OnAccentDisabled = Rgb(0xA0A0A0);
        }
        else
        {
            Bg = Rgb(0xF3F3F3); CardBg = Rgb(0xFBFBFB); CardBorder = Rgb(0xE5E5E5); MenuBg = Rgb(0xF9F9F9);
            Fg = Rgb(0x1B1B1B); FgSecondary = Rgb(0x5D5D5D); FgDisabled = Rgb(0xA0A0A0);
            ControlFill = Rgb(0xFFFFFF); ControlFillHover = Rgb(0xF7F7F7); ControlFillPressed = Rgb(0xF2F2F2);
            ControlBorder = Rgb(0xDADADA); ControlStrong = Rgb(0x8A8A8A); InputFocused = Rgb(0xFFFFFF);
            SubtleHover = Rgb(0xEAEAEA); Divider = Rgb(0xE5E5E5);
            AccentDisabled = Rgb(0xC2C2C2); OnAccentDisabled = Rgb(0xFFFFFF);
        }

        var (light, dark) = CustomAccent is { } c
            ? (Mix(c, Color.White, 0.35), Mix(c, Color.Black, 0.12))
            : SystemAccentVariants();
        Accent = IsDark ? light : dark;
        AccentHover = Mix(Accent, Bg, 0.10);
        AccentPressed = Mix(Accent, Bg, 0.22);
        AccentSubtle = Mix(Accent, CardBg, IsDark ? 0.80 : 0.88);
        OnAccent = Luma(Accent) > 0.55 ? Color.Black : Color.White;
    }

    // ---------- applying to controls ----------

    public static void Apply(Form form)
    {
        form.BackColor = Bg;
        form.ForeColor = Fg;
        foreach (Control c in form.Controls) ApplyTree(c, Bg);
        Native.ApplyWindowTheme(form);
        form.Invalidate(true);
    }

    static void ApplyTree(Control c, Color back)
    {
        switch (c)
        {
            case Card:
                c.BackColor = back;
                foreach (Control child in c.Controls) ApplyTree(child, CardBg);
                c.Invalidate();
                return;
            case NumberBox nb:
                nb.BackColor = back;
                nb.ApplyTheme();
                return;
            case Caption:
                c.BackColor = back;
                c.ForeColor = FgSecondary;
                break;
            default:
                c.BackColor = back;
                c.ForeColor = Fg;
                break;
        }
        foreach (Control child in c.Controls) ApplyTree(child, back);
        c.Invalidate();
    }

    // ---------- system values ----------

    static bool SystemUsesDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch (Exception ex) when (ex is SecurityException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    static byte[]? AccentPalette()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent");
            return key?.GetValue("AccentPalette") is byte[] p && p.Length >= 32 ? p : null;
        }
        catch (Exception ex) when (ex is SecurityException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Windows accent color (base shade).</summary>
    public static Color SystemAccentBase()
    {
        if (AccentPalette() is { } p) return Color.FromArgb(p[12], p[13], p[14]);
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM");
            if (key?.GetValue("AccentColor") is int v) // 0xAABBGGRR
                return Color.FromArgb(v & 0xFF, (v >> 8) & 0xFF, (v >> 16) & 0xFF);
        }
        catch (Exception ex) when (ex is SecurityException or IOException or UnauthorizedAccessException) { }
        return Color.FromArgb(0x00, 0x78, 0xD4);
    }

    /// <summary>(Light2 for dark mode, Dark1 for light mode), as Windows 11 itself uses them.</summary>
    static (Color Light2, Color Dark1) SystemAccentVariants()
    {
        if (AccentPalette() is { } p)
            return (Color.FromArgb(p[4], p[5], p[6]), Color.FromArgb(p[16], p[17], p[18]));
        var b = SystemAccentBase();
        return (Mix(b, Color.White, 0.35), Mix(b, Color.Black, 0.12));
    }

    // ---------- color helpers ----------

    static Color Rgb(int rgb) => Color.FromArgb((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);

    public static Color Mix(Color a, Color b, double t) => Color.FromArgb(
        (int)Math.Round(a.R + (b.R - a.R) * t),
        (int)Math.Round(a.G + (b.G - a.G) * t),
        (int)Math.Round(a.B + (b.B - a.B) * t));

    static double Luma(Color c) => (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255.0;

    public static string ToHex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    public static Color? Parse(string? hex)
    {
        if (hex is { Length: 7 } && hex[0] == '#' &&
            int.TryParse(hex.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int v))
            return Rgb(v);
        return null;
    }
}
