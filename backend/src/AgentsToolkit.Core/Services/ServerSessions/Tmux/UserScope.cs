using AgentsToolkit.Core.Processes;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.ServerSessions.Tmux;

/// <summary>
///     The tray's tmux server started in a scope of the service user's systemd manager (<c>systemd-run --user --scope</c>):
///     with linger (setup enables it) that is the one start that outlives the last logout even where an administrator set
///     <c>KillUserProcesses=yes</c> (S6). Where there is no user manager (no systemd, a container) the server is started
///     plainly; on Debian's and Ubuntu's defaults it outlives the logout as well.
/// </summary>
public static class UserScope
{
    public const string Program = "systemd-run";

    /// <summary>The manager's private socket lives here; without it <c>systemd-run --user</c> cannot reach the manager.</summary>
    public const string RuntimeDirVariable = "XDG_RUNTIME_DIR";

    private static readonly string[] Options = ["--user", "--scope", "--quiet", "--collect", "--"];

    /// <summary><paramref name="command" /> run in a new scope of the user's manager, in this terminal.</summary>
    public static ProcessStartSpec Wrap(ProcessStartSpec command)
    {
        return command with { FileName = Program, Arguments = [.. Options, command.FileName, .. command.Arguments] };
    }

    /// <summary>Whether a scope can be made here: a runtime folder is known and a trial scope runs.</summary>
    public static bool IsAvailable(ICommandRunner runner, string? runtimeDir)
    {
        return runtimeDir is { Length: > 0 } && Directory.Exists(runtimeDir) &&
               runner.Run(new ProcessStartSpec(Program, [.. Options, "true"], ProcessStartSpec.NoEnvironment, null))
                   .Succeeded;
    }
}
