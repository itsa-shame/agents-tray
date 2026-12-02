using System.ComponentModel;
using System.Diagnostics;
using AgentsTray.Core.IO;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Versions;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli.Commands;

/// <summary>
///     One command of the CLI. Program finds it by <see cref="Name" />, lists its <see cref="Usage" /> and sets the
///     terminal and the log up as its <see cref="Window" /> says. <see cref="RunAsync(IReadOnlyList{string}, ILogger)" />
///     reads the arguments, runs the command, reports a <see cref="CommandFailure" /> and keeps the window open where the
///     window asks for it.
/// </summary>
internal abstract class Command
{
    public abstract string Name { get; }

    /// <summary>Its part of the usage text: the syntax on the first line, below it what the command does, indented.</summary>
    public abstract string Usage { get; }

    public abstract CommandWindow Window { get; }

    /// <summary>The arguments that take a value ("--agent").</summary>
    protected virtual IReadOnlyCollection<string> Options => [];

    /// <summary>The arguments that stand on their own ("--sign-in").</summary>
    protected virtual IReadOnlyCollection<string> Flags => [];

    /// <param name="args">The arguments after the command's name.</param>
    public async Task<int> RunAsync(IReadOnlyList<string> args, ILogger logger)
    {
        if (Window is CommandWindow.AgentTab or CommandWindow.ToolWindow)
            // Ctrl+C belongs to the agent or the tool running in this terminal; the CLI only waits for it.
            Console.CancelKeyPress += (_, e) => e.Cancel = true;

        int code;
        var failed = false;
        try
        {
            code = await RunAsync(Arguments.Read(args, Options, Flags), logger);
        }
        catch (CommandFailure failure)
        {
            logger.LogError(failure.InnerException, "{Problem}", failure.Message);
            code = failure.ExitCode;
            failed = true;
        }

        if (Window == CommandWindow.ToolWindow || (Window == CommandWindow.AgentTab && failed))
        {
            logger.LogInformation("Press Enter to close this window.");
            Console.ReadLine();
        }

        return code;
    }

    protected abstract Task<int> RunAsync(Arguments arguments, ILogger logger);

    /// <summary>
    ///     An install method's own command (a switch, an install, an uninstall): shows it, runs it in this terminal for the
    ///     user to watch and answer, without the agent-session variables an app may have inherited, and waits for it.
    /// </summary>
    protected static int RunVisibly(SwitchPlan.Run run, ILogger logger)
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
