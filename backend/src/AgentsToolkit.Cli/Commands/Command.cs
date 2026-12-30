using System.ComponentModel;
using System.Diagnostics;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Settings.Keys;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Installations;
using AgentsToolkit.Core.Services.Installations.Feeds;
using AgentsToolkit.Core.Services.Launch.Commands;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Processes;
using AgentsToolkit.Persistence;
using AgentsToolkit.Persistence.Repositories;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Commands;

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

    /// <summary>
    ///     Whether the data folder must be private (0700) before anything is written there, its log included: on a server,
    ///     where other users may look around (relay).
    /// </summary>
    public virtual bool PrivateDataFolder => false;

    /// <summary>The arguments that take a value ("--agent").</summary>
    protected virtual IReadOnlyCollection<string> Options => [];

    /// <summary>The arguments that stand on their own ("--sign-in").</summary>
    protected virtual IReadOnlyCollection<string> Flags => [];

    /// <summary>How many values without a name the command takes (askpass's prompt).</summary>
    protected virtual int MaxPositionals => 0;

    /// <summary>Whether the command hands on what follows <c>--</c> (<see cref="Arguments.Passed" />).</summary>
    protected virtual bool Passes => false;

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
            code = await RunAsync(Arguments.Read(args, Options, Flags, MaxPositionals, Passes), logger);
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
    ///     user to watch and answer, and waits for it.
    /// </summary>
    protected static int RunVisibly(SwitchPlan.Run run, ILogger logger)
    {
        logger.LogInformation("> {Command}", run.Display);
        using var process = Process.Start(StartInfoFor(run.Spec))
                            ?? throw new Win32Exception($"{run.Spec.FileName} did not start.");
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            logger.LogWarning("{Program} exited with code {ExitCode}.", Path.GetFileName(run.Spec.FileName),
                process.ExitCode);
        }

        return process.ExitCode;
    }

    /// <summary>
    ///     A program started in this terminal, without the agent-session variables an app may have inherited (the tray
    ///     opens the terminal, and a Claude session may have opened the tray).
    /// </summary>
    protected static ProcessStartInfo StartInfoFor(ProcessStartSpec spec)
    {
        var info = new ProcessStartInfo(spec.FileName)
            { UseShellExecute = false, WorkingDirectory = spec.WorkingDirectory ?? "" };
        foreach (var argument in spec.Arguments) info.ArgumentList.Add(argument);

        ProcessEnvironment.Remove(info, ClaudeCommand.VariablesToDrop(Host.Current, info.Environment.Keys.ToList()));
        return info;
    }

    /// <summary>What the versions page sees, for a command: the subscriptions are read from the settings when asked for.</summary>
    protected static IInstallationService InstallationFor(AppPaths paths, IAgentsService agents, IHttpText http,
        ILogger logger)
    {
        return new InstallationService(agents, paths, () => AccountsFrom(SettingsFor(paths, logger)).Accounts,
            http);
    }

    /// <summary>
    ///     The settings store the app writes: the database, migrated, with config.json and accounts.json of an earlier
    ///     version imported once (whichever of the app and the CLI opens it first does that).
    /// </summary>
    protected static IUnitOfWorkFactory SettingsFor(AppPaths paths, ILogger logger)
    {
        try
        {
            return AppStorage.Open(paths, AppConfig.Defaults(Host.HomeDirectory()), DateTimeOffset.UtcNow, logger,
                DatabaseKeys.For(paths));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new CommandFailure($"The tray app's settings could not be read: {error.Message}", cause: error);
        }
    }

    /// <summary>The settings; the defaults while the app has saved none.</summary>
    protected static AppConfig ConfigFrom(IUnitOfWorkFactory settings)
    {
        return FromSettings(() => AppStorage.ReadConfig(settings, AppConfig.Defaults(Host.HomeDirectory())));
    }

    /// <summary>The subscriptions; the main one of each agent while the app has saved none.</summary>
    protected static AccountsState AccountsFrom(IUnitOfWorkFactory settings)
    {
        return FromSettings(() => AppStorage.ReadAccounts(settings, DateTimeOffset.UtcNow));
    }

    /// <summary>A read of the settings; its storage error ends the command with the cause.</summary>
    protected static T FromSettings<T>(Func<T> read)
    {
        try
        {
            return read();
        }
        catch (StorageException error)
        {
            throw new CommandFailure($"The tray app's settings could not be read: {error.Message}", cause: error);
        }
    }
}
