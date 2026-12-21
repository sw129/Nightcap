namespace Nightcap.Tests;

/// <summary>Separate wall time and elapsed time. No system clock or power state is changed.</summary>
sealed class TestClock : TimeProvider
{
    public DateTimeOffset Wall = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
    long elapsed;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    public override DateTimeOffset GetUtcNow() => Wall;
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;
    public override long GetTimestamp() => elapsed;

    public void Advance(int minutes)
    {
        Wall = Wall.AddMinutes(minutes);
        elapsed += TimeSpan.FromMinutes(minutes).Ticks;
    }
}

static class Checks
{
    static int passed;

    static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
        Console.WriteLine($"PASS {description}");
        passed++;
    }

    [STAThread]
    static void Main(string[] args)
    {
        if (args is ["--screenshots"])
        {
            Screenshots.Save();
            return;
        }

        var clock = new TestClock();
        var scheduler = new Scheduler(clock);
        List<int> warnings = [];
        List<(PowerAction, bool)> due = [];
        List<PowerAction> missed = [];
        scheduler.Warning += warnings.Add;
        scheduler.Due += (action, force) => due.Add((action, force));
        scheduler.Missed += missed.Add;

        void Start(int minutes) => scheduler.Start(PowerAction.Shutdown,
            ScheduleTime.After(TimeSpan.FromMinutes(minutes)), true);

        void Advance(int minutes)
        {
            clock.Advance(minutes);
            scheduler.Poll();
        }

        Start(10);
        Check(scheduler.IsActive && scheduler.Target == clock.Wall.DateTime.AddMinutes(10), "start");
        scheduler.Cancel();
        Advance(10);
        Check(!scheduler.IsActive && due.Count == 0, "cancel");

        Start(10);
        Advance(5);
        scheduler.Poll();
        Advance(4);
        scheduler.Poll();
        Check(warnings.SequenceEqual([5, 1]), "one warning per threshold");
        scheduler.Postpone(TimeSpan.FromMinutes(15));
        Check(scheduler.Remaining == TimeSpan.FromMinutes(16), "postpone");
        Advance(15);
        Check(warnings.SequenceEqual([5, 1, 1]), "rearm and skip stale warning");
        Advance(1);
        scheduler.Poll();
        Check(due.SequenceEqual([(PowerAction.Shutdown, true)]) && !scheduler.IsActive, "fire once");

        warnings.Clear();
        Start(1);
        Check(warnings.SequenceEqual([1]), "immediate short warning");
        Start(5);
        Check(warnings.SequenceEqual([1, 5]), "immediate five-minute warning");
        Advance(1);
        Check(due.Count == 1, "reschedule replaces old action");
        Advance(7);
        Check(missed.SequenceEqual([PowerAction.Shutdown]) && due.Count == 1, "skip three minutes late");

        Start(60);
        clock.Wall = clock.Wall.AddHours(1);
        Advance(1);
        Check(scheduler.Remaining == TimeSpan.FromMinutes(59), "delay ignores clock change");
        clock.Wall = clock.Wall.AddHours(-2);
        Advance(61);
        Check(due.Count == 2, "fire at two-minute tolerance");

        scheduler.Start(PowerAction.Sleep, ScheduleTime.At(clock.Wall.DateTime.AddHours(1)), true);
        clock.Wall = clock.Wall.AddHours(1);
        scheduler.Poll();
        Check(due.Last() == (PowerAction.Sleep, false), "local time follows clock and sleep ignores force");

        string prefix = Guid.NewGuid().ToString("N");
        using var live = new EventWaitHandle(false, EventResetMode.AutoReset, Program.ShowEventName(false) + prefix);
        Check(!Program.TryShow(Program.ShowEventName(true) + prefix) && !live.WaitOne(0),
            "test launch cannot signal live mode");
        Check(Program.TryShow(Program.ShowEventName(false) + prefix) && live.WaitOne(0),
            "matching launch opens existing instance");
        Console.WriteLine($"{passed} checks passed");
    }
}
