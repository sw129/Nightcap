namespace Nightcap;

/// <summary>A delay follows elapsed time. A fixed target follows local wall time.</summary>
public readonly record struct ScheduleTime
{
    internal DateTime? Local { get; private init; }
    internal TimeSpan Delay { get; private init; }

    public static ScheduleTime At(DateTime local) => new() { Local = local };
    public static ScheduleTime After(TimeSpan delay) => new() { Delay = delay };
}

/// <summary>Single pending action. The UI thread calls Poll once per second.</summary>
public sealed class Scheduler(TimeProvider clock)
{
    static readonly TimeSpan MissedTolerance = TimeSpan.FromMinutes(2);
    DateTime? localTarget;
    long started;
    TimeSpan delay;
    int nextWarning;

    DateTime Now => clock.GetLocalNow().DateTime;
    TimeSpan UntilTarget => localTarget is { } local ? local - Now : delay - clock.GetElapsedTime(started);

    public DateTime? Target => !IsActive ? null : localTarget ?? TimeZoneInfo.ConvertTime(clock.GetUtcNow() + UntilTarget, clock.LocalTimeZone).DateTime;
    public PowerAction PendingAction { get; private set; }
    public bool Force { get; private set; }
    public bool IsActive { get; private set; }
    public TimeSpan Remaining
    {
        get
        {
            var left = IsActive ? UntilTarget : TimeSpan.Zero;
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }
    }

    public event Action? StateChanged;
    public event Action? Tick;
    public event Action<int>? Warning;
    public event Action<PowerAction, bool>? Due;
    public event Action<PowerAction>? Missed;

    public void Start(PowerAction action, ScheduleTime time, bool force)
    {
        PendingAction = action;
        Force = force && PowerActions.SupportsForce(action);
        localTarget = time.Local;
        started = clock.GetTimestamp();
        delay = time.Delay;
        IsActive = true;
        nextWarning = 5;
        StateChanged?.Invoke();
        CheckWarning(Remaining);
    }

    /// <summary>Postponement always adds elapsed time, including after a late wake.</summary>
    public void Postpone(TimeSpan by)
    {
        if (IsActive) Start(PendingAction, ScheduleTime.After(Remaining + by), Force);
    }

    public void Cancel()
    {
        if (!IsActive) return;
        IsActive = false;
        StateChanged?.Invoke();
    }

    void CheckWarning(TimeSpan left)
    {
        if (nextWarning == 0 || left > TimeSpan.FromMinutes(nextWarning)) return;
        int minutes = left <= TimeSpan.FromMinutes(1) ? 1 : 5;
        nextWarning = minutes == 5 ? 1 : 0;
        Warning?.Invoke(minutes);
    }

    public void Poll()
    {
        if (!IsActive) return;
        var left = UntilTarget;
        if (left > TimeSpan.Zero)
        {
            Tick?.Invoke();
            CheckWarning(left);
            return;
        }

        var action = PendingAction;
        var force = Force;
        Cancel();
        if (left < -MissedTolerance) Missed?.Invoke(action);
        else Due?.Invoke(action, force);
    }
}
