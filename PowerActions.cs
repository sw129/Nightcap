using System.Diagnostics;

namespace Nightcap;

public enum PowerAction { Shutdown, Restart, Sleep, Hibernate, LogOff }

public static class PowerActions
{
    static readonly string ShutdownExe = Path.Combine(Environment.SystemDirectory, "shutdown.exe");

    public static bool SupportsForce(PowerAction action) =>
        action is PowerAction.Shutdown or PowerAction.Restart or PowerAction.LogOff;

    static string? ShutdownArgs(PowerAction action, bool force)
    {
        string f = force ? " /f" : "";
        return action switch
        {
            PowerAction.Shutdown => "/s /t 0" + f,
            PowerAction.Restart => "/r /t 0" + f,
            PowerAction.LogOff => "/l" + f, // /l cannot be combined with /t
            _ => null,
        };
    }

    public static string Describe(PowerAction action, bool force) => action switch
    {
        PowerAction.Sleep => "Application.SetSuspendState(PowerState.Suspend)",
        PowerAction.Hibernate => "Application.SetSuspendState(PowerState.Hibernate)",
        _ => $"shutdown.exe {ShutdownArgs(action, force)}",
    };

    /// <returns>false if the action could not be performed.</returns>
    public static bool Execute(PowerAction action, bool force)
    {
        switch (action)
        {
            case PowerAction.Sleep:
                return Application.SetSuspendState(PowerState.Suspend, false, false);
            case PowerAction.Hibernate:
                return Application.SetSuspendState(PowerState.Hibernate, false, false);
            default:
                try
                {
                    var psi = new ProcessStartInfo(ShutdownExe, ShutdownArgs(action, force)!)
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true,
                    };
                    using var p = Process.Start(psi);
                    if (p is null) return false;
                    return !p.WaitForExit(5000) || p.ExitCode == 0;
                }
                catch (System.ComponentModel.Win32Exception)
                {
                    return false;
                }
        }
    }
}
