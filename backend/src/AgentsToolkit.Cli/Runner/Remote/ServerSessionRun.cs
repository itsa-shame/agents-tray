using System.ComponentModel;
using System.Diagnostics;
using AgentsToolkit.Cli.Commands;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Remote.Config;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Core.Services.ServerSessions;
using AgentsToolkit.Core.Services.ServerSessions.Tmux;
using AgentsToolkit.Domain.Processes;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Runner.Remote;

/// <summary>
///     <c>run --machine</c>: the local runner of a server's session (docs/remote-agents/PLAN.md, Launching). It runs
///     <c>ssh -t</c> with the tray's SSH configuration into the server's <c>attach</c> and wraps that ssh exactly as it
///     wraps a local agent: attached to the local backend with the server and the launch, so the card's Focus selects this
///     tab and Stop closes it; the Windows job or the Unix process group holds ssh. When ssh ends the session goes on in
///     tmux on the server (detached), unless the server ended it. On Windows ssh logs into a file, where the server's exit
///     code is read (<see cref="SshExitLog" />: Windows' ssh crashes as it exits, which looked like a lost connection).
/// </summary>
internal sealed class ServerSessionRun(AppPaths paths, ILogger logger)
{
    /// <summary>How long a run whose ssh failed waits for the stop the backend may be sending (the server ended it).</summary>
    private static readonly TimeSpan StopGrace = TimeSpan.FromSeconds(2);

    /// <param name="launch">The launch: its pass (written by the backend) is used up first, so a restored terminal starts nothing.</param>
    /// <param name="serverFolder">The folder's copy on the server for a new launch; null attaches to a running session only.</param>
    public async Task<int> RunAsync(RunRequest request, string machine, string launch, string? serverFolder)
    {
        if (!new Core.Services.Launch.Ide.IdeLaunchPasses(paths).TakePass(launch, DateTimeOffset.UtcNow))
        {
            logger.LogInformation("This terminal ran an earlier launch's command again; nothing to start.");
            return ExitCodes.Ok;
        }

        var exitLog = OperatingSystem.IsWindows()
            ? Path.Combine(Path.GetTempPath(), $"agents-toolkit-attach-{Guid.NewGuid():N}.log")
            : null;
        var spec = SshSpec(machine, launch, serverFolder, request, exitLog);
        using var runnerLog = RunnerLog.Create(paths.LogDir);
        var runnerLogger = runnerLog.CreateLogger(RunnerLog.Category);
        using var system = RunnerPlatforms.Prepare(Host.Current, runnerLogger);
        using var ssh = Start(spec);
        using var platform = new RemoteRunnerPlatform(system, ssh);
        var attach = new RunnerAttach(RunnerProtocol.Version, Environment.ProcessId, ssh.Id, request.Agent,
            request.AccountId, request.Folder, platform.Can, DateTimeOffset.UtcNow, BackendBuild.Current, platform.Tty,
            launch, machine);
        runnerLogger.LogInformation("runner: {What} session {Launch} on server {Machine} through ssh pid {Ssh}",
            serverFolder is null ? "attaching to" : "starting", launch, machine, ssh.Id);
        await using var runner = new RunnerSession(Path.Combine(paths.DataDir, BackendProtocol.InstanceFolder), attach,
            platform, runnerLogger);
        runner.Start();
        await ssh.WaitForExitAsync();
        var code = ExitCodeOf(ssh.ExitCode, exitLog);
        if (code != 0 && runner.IsAttached) await platform.WaitForStopAsync(StopGrace);

        var exitCode = platform.Stopped ? ExitCodes.Ok : code;
        runnerLogger.LogInformation("runner: ssh of session {Launch} ended with {Code}{Stopped}", launch, code,
            platform.Stopped ? " (stopped)" : "");
        await runner.EndAsync(exitCode, platform.Stopped);
        if (platform.Stopped && platform.CloseWindowAsked) platform.CloseWindow();
        return Outcome(code, exitCode, launch);
    }

    /// <summary>
    ///     The run's exit code, told: the session ended on the server (0), it was not running any more, or the connection
    ///     ended while it goes on there.
    /// </summary>
    private int Outcome(int sshCode, int exitCode, string launch)
    {
        if (exitCode == ExitCodes.Ok) return exitCode;

        if (sshCode == ExitCodes.SessionGone)
            throw new CommandFailure($"The session {launch} is not running on the server any more.");

        logger.LogWarning(
            "The connection to the server ended (ssh exit code {Code}). The agent goes on there: open it again from " +
            "its row on the tray's card.", sshCode);
        return exitCode;
    }

    /// <summary>ssh's code, or the server's from the log when ssh crashed; ssh's messages shown when it failed.</summary>
    private int ExitCodeOf(int sshCode, string? exitLog)
    {
        if (exitLog is null) return sshCode;

        var lines = SshExitLog.Read(exitLog);
        try
        {
            File.Delete(exitLog);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogDebug(error, "runner: could not delete ssh's log {Log}", exitLog);
        }

        var code = SshExitLog.ExitCode(sshCode, lines);
        if (code != 0)
            foreach (var message in SshExitLog.Messages(lines)) logger.LogWarning("{Message}", message);
        return code;
    }

    /// <param name="exitLog">Where ssh logs (Windows); null: ssh's own output.</param>
    private ProcessStartSpec SshSpec(string machine, string launch, string? serverFolder, RunRequest request,
        string? exitLog)
    {
        if (!File.Exists(paths.SshConfigFile))
            throw new CommandFailure(
                $"The tray's SSH configuration ({paths.SshConfigFile}) is missing: start the tray once to write it.");

        var ssh = SshExecutable.Find(SshExecutable.Ssh)
                  ?? throw new CommandFailure("OpenSSH's ssh is not installed on this computer.");
        var target = new SshTarget(paths.SshConfigFile, SshConfigText.HostOf(machine));
        var styled = StyledUnderlines.Drawn(Environment.GetEnvironmentVariable);
        var attach = SshCommandLine.Attach(ssh, target, AttachCommands.ForSsh(launch, serverFolder, request, styled,
            ServerNames.Of(SshConfigText.UserIn(File.ReadAllText(paths.SshConfigFile), machine))));
        return exitLog is null ? attach : attach with { Arguments = [.. SshExitLog.Options(exitLog), .. attach.Arguments] };
    }

    /// <summary>ssh in this terminal (its input, output and size are the session's).</summary>
    private static Process Start(ProcessStartSpec spec)
    {
        var info = new ProcessStartInfo(spec.FileName) { UseShellExecute = false };
        foreach (var argument in spec.Arguments) info.ArgumentList.Add(argument);
        ProcessEnvironment.Apply(info, spec.Environment);
        try
        {
            return Process.Start(info) ?? throw new CommandFailure($"Could not start {spec.FileName}.");
        }
        catch (Win32Exception error)
        {
            throw new CommandFailure($"Could not start {spec.FileName}: {error.Message}", cause: error);
        }
    }
}
