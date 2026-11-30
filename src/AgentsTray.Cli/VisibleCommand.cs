using System.ComponentModel;
using System.Diagnostics;
using AgentsTray.Core.IO;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Versions;

namespace AgentsTray.Cli;

/// <summary>An install method's own command (a switch, an install), run in this terminal for the user to watch and answer.</summary>
internal static class VisibleCommand
{
    /// <summary>
    ///     Shows the command, runs it here without the agent-session variables an app may have inherited, and waits for
    ///     it.
    /// </summary>
    public static int Run(SwitchPlan.Run run)
    {
        Console.WriteLine("> " + run.Display);
        var info = new ProcessStartInfo(run.Spec.FileName)
            { UseShellExecute = false, WorkingDirectory = run.Spec.WorkingDirectory ?? "" };
        foreach (var argument in run.Spec.Arguments) info.ArgumentList.Add(argument);

        ProcessEnvironment.Remove(info, ClaudeCommand.VariablesToDrop(Host.Current, info.Environment.Keys.ToList()));
        using var process = Process.Start(info) ?? throw new Win32Exception($"{run.Spec.FileName} did not start.");
        process.WaitForExit();
        return process.ExitCode;
    }
}