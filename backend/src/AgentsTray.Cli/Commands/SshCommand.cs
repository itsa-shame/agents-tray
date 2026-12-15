using System.ComponentModel;
using System.Diagnostics;
using AgentsTray.Core.Services.Remote.Ssh;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli.Commands;

/// <summary>
///     A server's command in a terminal the tray opened on Windows (a sign-in, <c>claude setup-token</c>, a CLI's install),
///     or on Linux for one whose window must stay (setup-token): the system's ssh with the given arguments, its exit code
///     the server's (<see cref="SshExitLog" />: Windows' ssh crashes as it exits). Done well, the tab closes; with
///     <c>--keep</c> it stays until Enter (setup-token's token is read from it). A failure says so and waits for Enter,
///     then ends with 0: Windows Terminal keeps a tab whose command failed and offers to run it again, which would start
///     the sign-in anew.
/// </summary>
internal sealed class SshCommand : Command
{
    private const string KeepFlag = "--keep";

    public override string Name => "ssh";

    public override string Usage =>
        """
        ssh [--keep] -- <ssh arguments>
            runs the system's ssh with these arguments and ends with the server's exit code, which Windows' ssh loses
            when it crashes at its exit; --keep: the window stays until Enter.
        """;

    // Ctrl+C belongs to ssh and the command on the server; the CLI only waits for it.
    public override CommandWindow Window => CommandWindow.AgentTab;

    protected override IReadOnlyCollection<string> Flags => [KeepFlag];

    protected override bool Passes => true;

    protected override Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        if (arguments.Passed.Count == 0) throw new CommandFailure("ssh: no ssh arguments after --.", ExitCodes.Usage);

        var ssh = SshExecutable.Find(SshExecutable.Ssh)
                  ?? throw new CommandFailure("OpenSSH's ssh is not installed on this computer.");
        var log = Path.Combine(Path.GetTempPath(), $"agents-tray-ssh-{Guid.NewGuid():N}.log");
        int code;
        try
        {
            var sshCode = Run(ssh, [.. SshExitLog.Options(log), .. arguments.Passed]);
            var lines = SshExitLog.Read(log);
            code = SshExitLog.ExitCode(sshCode, lines);
            if (code != ExitCodes.Ok)
                foreach (var message in SshExitLog.Messages(lines)) logger.LogWarning("{Message}", message);
            logger.LogDebug("ssh: ended {Code} (ssh {Raw})", code, sshCode);
        }
        finally
        {
            TryDelete(log);
        }

        if (code != ExitCodes.Ok)
            logger.LogError("The command on the server ended with {Code}.", code);
        if (code != ExitCodes.Ok || arguments.Has(KeepFlag))
        {
            logger.LogInformation("Press Enter to close this window.");
            Console.ReadLine();
        }

        return Task.FromResult(ExitCodes.Ok);
    }

    /// <summary>ssh in this terminal: its input, output and size are the server command's.</summary>
    private static int Run(string ssh, IReadOnlyList<string> arguments)
    {
        var info = new ProcessStartInfo(ssh) { UseShellExecute = false };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        try
        {
            using var process = Process.Start(info) ?? throw new CommandFailure($"Could not start {ssh}.");
            process.WaitForExit();
            return process.ExitCode;
        }
        catch (Win32Exception error)
        {
            throw new CommandFailure($"Could not start {ssh}: {error.Message}", cause: error);
        }
    }

    private static void TryDelete(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // A log left in the temporary folder holds no secret (ssh's debug level names hosts and keys' types only).
        }
    }
}
