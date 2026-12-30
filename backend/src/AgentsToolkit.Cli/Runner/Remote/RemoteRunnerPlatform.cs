using System.Diagnostics;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Cli.Runner.Remote;

/// <summary>
///     The runner's platform when its program is the <c>ssh</c> that shows a server's session (docs/remote-agents/PLAN.md,
///     Launching): the system's platform does the work on <c>ssh</c> (Windows: the job and the console tab; macOS, Linux:
///     the process group), and a stop that comes after <c>ssh</c> has already ended (the server ended the session first,
///     so its tmux client left and ssh with it) still counts: the run then ends as a success and its tab closes, whatever
///     code the Windows client crashed with on its way out.
/// </summary>
internal sealed class RemoteRunnerPlatform(IRunnerPlatform system, Process ssh) : IRunnerPlatform
{
    public IReadOnlyList<string> Can => system.Can;

    public bool Stopped => Volatile.Read(ref _stopped) || system.Stopped;

    public bool CloseWindowAsked => Volatile.Read(ref _closeWindow) || system.CloseWindowAsked;

    public string? Tty => system.Tty;

    private bool _closeWindow;
    private bool _stopped;

    /// <summary>Nothing: the system's platform is the caller's to dispose (it was made before ssh started).</summary>
    public void Dispose()
    {
    }

    public RunnerFocusResult Focus(int pid)
    {
        return system.Focus(pid);
    }

    public RunnerStopResult Stop(int pid, int spare, bool closeWindow)
    {
        if (pid != ssh.Id || !HasEnded()) return system.Stop(pid, spare, closeWindow);

        Volatile.Write(ref _closeWindow, closeWindow);
        Volatile.Write(ref _stopped, true);
        return new RunnerStopResult(0, 0);
    }

    public RunnerTypeResult Type(string text, bool secondUnfolds, bool send)
    {
        return system.Type(text, secondUnfolds, send);
    }

    public void CloseWindow()
    {
        system.CloseWindow();
    }

    /// <summary>Waits until a stop came or <paramref name="time" /> passed: whether one came.</summary>
    public async Task<bool> WaitForStopAsync(TimeSpan time)
    {
        var until = Stopwatch.StartNew();
        while (!Stopped && until.Elapsed < time) await Task.Delay(TimeSpan.FromMilliseconds(100)).ConfigureAwait(false);

        return Stopped;
    }

    private bool HasEnded()
    {
        try
        {
            return ssh.HasExited;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }
}
