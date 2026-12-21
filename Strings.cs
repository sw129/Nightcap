using System.Globalization;

namespace Nightcap;

public enum Lang { Ru, En }

/// <summary>Localized UI strings (RU / EN) with live switching.</summary>
public static class L
{
    static readonly Dictionary<string, (string Ru, string En)> Map = new()
    {
        ["Action.Shutdown"] = ("Выключение", "Shut down"),
        ["Action.Restart"] = ("Перезагрузка", "Restart"),
        ["Action.Sleep"] = ("Сон", "Sleep"),
        ["Action.Hibernate"] = ("Гибернация", "Hibernate"),
        ["Action.LogOff"] = ("Выход из системы", "Sign out"),

        ["Menu.Schedule"] = ("Запланировать…", "Schedule…"),
        ["Menu.Quick"] = ("{0} через…", "{0} in…"),
        ["Menu.Cancel"] = ("Отменить", "Cancel"),
        ["Menu.Language"] = ("Язык / Language", "Language / Язык"),
        ["Menu.Exit"] = ("Выход", "Exit"),

        ["Status.Idle"] = ("Ничего не запланировано", "Nothing scheduled"),
        ["Status.Active"] = ("{0} в {1} (через {2})", "{0} at {1} (in {2})"),
        ["Tip.Active"] = ("{0} через {1}", "{0} in {1}"),

        ["Min"] = ("{0} мин", "{0} min"),
        ["Hour"] = ("{0} ч", "{0} h"),
        ["Today"] = ("сегодня", "today"),
        ["Tomorrow"] = ("завтра", "tomorrow"),
        ["When"] = ("{0} в {1}", "{0} at {1}"),

        ["Tab.Timer"] = ("Таймер", "Timer"),
        ["Tab.Settings"] = ("Настройки", "Settings"),
        ["Section.Action"] = ("Действие", "Action"),
        ["Section.When"] = ("Когда", "When"),
        ["Section.Power"] = ("Питание", "Power"),
        ["Section.Appearance"] = ("Оформление", "Appearance"),

        ["Mode.In"] = ("Через время", "After a delay"),
        ["Mode.At"] = ("В точное время", "At a time"),
        ["Form.Minutes"] = ("мин", "min"),
        ["Form.AtHint"] = ("Сработает {0}", "Fires {0}"),
        ["Form.Force"] = ("Принудительно закрыть программы", "Force-close running apps"),
        ["Form.ForceHint"] = ("Несохранённые данные могут быть потеряны", "Unsaved work may be lost"),
        ["Form.Start"] = ("Запустить", "Start"),
        ["Form.Reschedule"] = ("Перезапустить", "Reschedule"),
        ["Form.Cancel"] = ("Отменить", "Cancel"),
        ["Form.Postpone"] = ("+15 мин", "+15 min"),
        ["Form.Idle"] = ("Не запланировано", "Not scheduled"),
        ["Form.IdleHint"] = ("Выберите действие и время, затем нажмите «Запустить»", "Pick an action and a time, then press Start"),

        ["Set.KeepAwake"] = ("Не давать компьютеру уснуть", "Keep the PC awake"),
        ["Set.KeepAwakeHint"] = ("Пока запущен Nightcap", "While Nightcap is running"),
        ["Set.KeepDisplay"] = ("Не выключать экран", "Keep the display on"),
        ["Set.KeepDisplayHint"] = ("Когда включён режим без сна", "While keep awake is on"),
        ["Set.Autostart"] = ("Запускать вместе с Windows", "Start with Windows"),
        ["Set.AutostartHint"] = ("Nightcap запустится свёрнутым в трей", "Nightcap starts minimized to the tray"),
        ["Set.Theme"] = ("Тема", "Theme"),
        ["Set.ThemeHint"] = ("Светлая, тёмная или как в системе", "Light, dark or as in Windows"),
        ["Theme.System"] = ("Системная", "System"),
        ["Theme.Light"] = ("Светлая", "Light"),
        ["Theme.Dark"] = ("Тёмная", "Dark"),
        ["Set.Accent"] = ("Акцентный цвет", "Accent color"),
        ["Accent.System"] = ("Как в Windows", "Windows accent"),
        ["Accent.Custom"] = ("Свой цвет…", "Custom color…"),
        ["Set.Language"] = ("Язык", "Language"),
        ["Set.Version"] = ("Nightcap {0}", "Nightcap {0}"),

        ["Menu.KeepAwake"] = ("Не давать уснуть", "Keep awake"),
        ["Menu.Settings"] = ("Настройки…", "Settings…"),
        ["Tip.Awake"] = ("Не даёт уснуть", "Keeping awake"),
        ["Error.Autostart"] = ("Не удалось изменить автозапуск: {0}", "Could not change autostart: {0}"),

        ["Warn.Hint"] = ("Сохраните работу. Действие можно отменить или отложить.",
                         "Save your work. You can still cancel or postpone."),
        ["Warn.Dismiss"] = ("Скрыть", "Dismiss"),

        ["Balloon.Scheduled"] = ("Запланировано: {0}, {1}", "Scheduled: {0}, {1}"),
        ["Balloon.Missed"] = ("Пропущено: {0}. Компьютер не работал в назначенное время.",
                              "Skipped: {0}. The PC was not running at the scheduled time."),
        ["Confirm.Exit"] = ("Запланированное действие будет отменено. Выйти?",
                            "The scheduled action will be cancelled. Exit?"),
        ["Error.Failed"] = ("Не удалось выполнить: {0}. Возможно, этот режим отключён в системе.",
                            "Failed to perform: {0}. This mode may be disabled on this system."),
        ["ModeConflict"] = ("Не удалось подключиться к Nightcap в выбранном режиме. Выйдите из запущенной копии через трей и повторите запуск.",
                            "Cannot connect to Nightcap in this mode. Exit the running copy from the tray and try again."),
        ["TestMode"] = ("Пробный режим", "Dry run"),
        ["Forced"] = ("{0} (принудительно)", "{0} (forced)"),
        ["Warn.Force"] = ("Программы закроются принудительно. Сохраните изменения сейчас.", "Apps will be forced to close. Save changes now."),
        ["Error.Awake"] = ("Windows не удалось изменить режим сна.", "Windows could not change the sleep prevention setting."),
        ["DryRun"] = ("Пробный режим (--dry-run). Сейчас выполнилось бы: {0}\n\n{1}",
                      "Dry run (--dry-run). Would perform now: {0}\n\n{1}"),
    };

    public static Lang Current { get; private set; } = FromSystem();

    public static event Action? Changed;

    public static Lang FromSystem() =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru" ? Lang.Ru : Lang.En;

    public static void Set(Lang lang)
    {
        if (lang == Current) return;
        Current = lang;
        Changed?.Invoke();
    }

    public static string T(string key) =>
        Map.TryGetValue(key, out var v) ? (Current == Lang.Ru ? v.Ru : v.En) : key;

    public static string F(string key, params object[] args) => string.Format(T(key), args);

    public static string AppName(bool dryRun) => dryRun ? $"Nightcap — {T("TestMode")}" : "Nightcap";

    public static string ActionName(PowerAction action, bool force = false)
    {
        var name = T($"Action.{action}");
        return force ? F("Forced", name) : name;
    }
}

public static class Fmt
{
    /// <summary>"1:05:09" or "4:59".</summary>
    public static string Remaining(TimeSpan ts)
    {
        ts = TimeSpan.FromSeconds(Math.Ceiling(Math.Max(0, ts.TotalSeconds)));
        int h = (int)ts.TotalHours;
        return h > 0 ? $"{h}:{ts.Minutes:00}:{ts.Seconds:00}" : $"{ts.Minutes}:{ts.Seconds:00}";
    }

    /// <summary>"15 мин" / "2 ч".</summary>
    public static string Duration(int minutes) =>
        minutes >= 60 && minutes % 60 == 0 ? L.F("Hour", minutes / 60) : L.F("Min", minutes);

    /// <summary>"сегодня в 23:30" / "tomorrow at 01:00" / "17.11 в 08:00".</summary>
    public static string When(DateTime t)
    {
        var today = DateTime.Today;
        string day = t.Date == today ? L.T("Today")
                   : t.Date == today.AddDays(1) ? L.T("Tomorrow")
                   : t.ToString("dd.MM");
        return L.F("When", day, t.ToString("HH:mm"));
    }
}
