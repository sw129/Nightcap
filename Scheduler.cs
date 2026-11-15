namespace Nightcap;

/// <summary>
/// Holds the single pending action and counts down to an absolute target time
/// (no drift: remaining time is always computed from <see cref="DateTime.Now"/>).
/// </summary>
public sealed class Scheduler : IDisposable
{
    /// <summary>Warn this many minutes before the action (descending).</summary>
    static readonly int[] WarnMinutes = [5, 1];

    /// <summary>If the PC was asleep and we wake up later than this past the target, skip the action.</summary>
    static readonly TimeSpan MissedTolerance = TimeSpan.FromMinutes(2);

    readonly System.Windows.Forms.Timer timer = new() { Interval = 1000 };
    readonly HashSet<int> warned = [];

    public DateTime? Target { get; private set; }
    public PowerAction PendingAction { get; private set; }
    public bool Force { get; private set; }
    public bool IsActive => Target.HasValue;

    public TimeSpan Remaining =>
        Target is { } t && t > DateTime.Now ? t - DateTime.Now : TimeSpan.Zero;

    /// <summary>Started, postponed or cancelled.</summary>
    public event Action? StateChanged;
    /// <summary>Every second while active.</summary>
    public event Action? Tick;
    /// <summary>Minutes left (5 or 1).</summary>
    public event Action<int>? Warning;
    /// <summary>Time to perform the action.</summary>
    public event Action<PowerAction, bool>? Due;
    /// <summary>The target passed while the PC was not running.</summary>
    public event Action<PowerAction>? Missed;

    public Scheduler() => timer.Tick += (_, _) => OnTimer();

    public void Start(PowerAction action, DateTime target, bool force)
    {
        PendingAction = action;
        Force = force;
        Target = target;
        ResetWarnings();
        timer.Start();
        StateChanged?.Invoke();
    }

    public void Postpone(TimeSpan by)
    {
        if (Target is not { } t) return;
        var now = DateTime.Now;
        Target = (t < now ? now : t) + by;
        ResetWarnings();
        StateChanged?.Invoke();
    }

    public void Cancel()
    {
        if (!IsActive) return;
        Stop();
        StateChanged?.Invoke();
    }

    void Stop()
    {
        timer.Stop();
        Target = null;
        warned.Clear();
    }

    /// <summary>Thresholds already inside the remaining time are not announced.</summary>
    void ResetWarnings()
    {
        warned.Clear();
        var rem = Remaining;
        foreach (var m in WarnMinutes)
            if (rem <= TimeSpan.FromMinutes(m)) warned.Add(m);
    }

    void OnTimer()
    {
        if (Target is not { } t) return;
        var late = DateTime.Now - t;
        var action = PendingAction;

        if (late > MissedTolerance)
        {
            Stop();
            StateChanged?.Invoke();
            Missed?.Invoke(action);
            return;
        }
        if (late >= TimeSpan.Zero)
        {
            var force = Force;
            Stop();
            StateChanged?.Invoke();
            Due?.Invoke(action, force);
            return;
        }

        var rem = -late;
        int? fire = null;
        foreach (var m in WarnMinutes)
        {
            if (!warned.Contains(m) && rem <= TimeSpan.FromMinutes(m))
            {
                warned.Add(m);
                fire = m; // keep the smallest if several thresholds pass at once
            }
        }
        Tick?.Invoke();
        if (fire is { } minutes) Warning?.Invoke(minutes);
    }

    public void Dispose() => timer.Dispose();
}
