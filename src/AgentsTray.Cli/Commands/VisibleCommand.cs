using System.ComponentModel;
using System.Diagnostics;
using AgentsTray.Core.IO;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Versions;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli.Commands;

/// <summary>An install method's own command (a switch, an install), run in this terminal for the user to watch and answer.</summary>
internal static class VisibleCommand
{
    /// <summary>
    ///     Shows the command, runs it here without the agent-session variables an app may have inherited, and waits for
    ///     it.
    /// </summary>
    public static int Run(SwitchPlan.Run run, ILogger logger)
    {
        logger.LogInformation("> {Command}", run.Display);
        var info = new ProcessStartInfo(run.Spec.FileName)
            { UseShellExecute = false, WorkingDirectory = run.Spec.WorkingDirectory ?? "" };
        foreach (var argument in run.Spec.Arguments) info.ArgumentList.Add(argument);

        ProcessEnvironment.Remove(info, ClaudeCommand.VariablesToDrop(Host.Current, info.Environment.Keys.ToList()));
        using var process = Process.Start(info) ?? throw new Win32Exception($"{run.Spec.FileName} did not start.");
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            logger.LogWarning("{Program} exited with code {ExitCode}.", Path.GetFileName(run.Spec.FileName),
                process.ExitCode);
        }

        return process.ExitCode;
    }
}