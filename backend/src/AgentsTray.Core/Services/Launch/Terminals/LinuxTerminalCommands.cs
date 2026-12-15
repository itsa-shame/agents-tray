using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Processes;

namespace AgentsTray.Core.Services.Launch.Terminals;

/// <summary>
///     A Linux terminal emulator running the CLI directly (no shell in between): <c>run --cwd</c> sets
///     the folder, so the only differences between terminals are how they take a command.
/// </summary>
public sealed class LinuxTerminalCommands(string terminal) : ITerminalCommands
{
    public string Terminal { get; } = terminal;

    public ProcessStartSpec ForAgent(LaunchRequest request, string cliPath, TerminalTarget target, ServerRun? server = null)
    {
        TerminalCommands.RequireFullPath(HostOs.Linux, cliPath, nameof(cliPath));
        var run = TerminalCommands.RunArguments(HostOs.Linux, request, server);
        run.InsertRange(1, ["--cwd", request.Folder]);
        return new ProcessStartSpec(Terminal, [.. LinuxTerminals.CommandPrefix(Terminal), cliPath, .. run],
            ProcessStartSpec.NoEnvironment, request.Folder);
    }

    public ProcessStartSpec ForProgram(string program, string folder)
    {
        TerminalCommands.RequireFullPath(HostOs.Linux, program, nameof(program));
        TerminalCommands.RequireFullPath(HostOs.Linux, folder, nameof(folder));
        return new ProcessStartSpec(Terminal, [.. LinuxTerminals.CommandPrefix(Terminal), program],
            TerminalCommands.WithoutNvim, folder);
    }

    /// <summary>A terminal emulator closes with its command, so the CLI runs setup-token and waits for Enter.</summary>
    public ProcessStartSpec ForSetupToken(string claudePath, string cliPath, string folder)
    {
        TerminalCommands.RequireFullPath(HostOs.Linux, cliPath, nameof(cliPath));
        TerminalCommands.RequireFullPath(HostOs.Linux, folder, nameof(folder));
        return new ProcessStartSpec(Terminal,
            [
                .. LinuxTerminals.CommandPrefix(Terminal), cliPath,
                .. TerminalCommands.SetupTokenArguments(HostOs.Linux, claudePath)
            ],
            ProcessStartSpec.NoEnvironment, folder);
    }

    public ProcessStartSpec ForSwitch(SwitchRequest request, string cliPath)
    {
        TerminalCommands.RequireFullPath(HostOs.Linux, cliPath, nameof(cliPath));
        return new ProcessStartSpec(Terminal,
            [
                .. LinuxTerminals.CommandPrefix(Terminal), cliPath,
                .. TerminalCommands.SwitchArguments(HostOs.Linux, request)
            ],
            ProcessStartSpec.NoEnvironment, request.Folder);
    }

    public ProcessStartSpec ForInstall(InstallRequest request, string cliPath)
    {
        TerminalCommands.RequireFullPath(HostOs.Linux, cliPath, nameof(cliPath));
        return new ProcessStartSpec(Terminal,
            [
                .. LinuxTerminals.CommandPrefix(Terminal), cliPath,
                .. TerminalCommands.InstallArguments(HostOs.Linux, request)
            ],
            ProcessStartSpec.NoEnvironment, request.Folder);
    }

    public ProcessStartSpec ForCommand(string program, IReadOnlyList<string> arguments, string folder, bool keepWindow)
    {
        TerminalCommands.RequireFullPath(HostOs.Linux, program, nameof(program));
        TerminalCommands.RequireFullPath(HostOs.Linux, folder, nameof(folder));
        return new ProcessStartSpec(Terminal, [.. LinuxTerminals.CommandPrefix(Terminal), program, .. arguments],
            ProcessStartSpec.NoEnvironment, folder);
    }

    public ProcessStartSpec ForUninstall(UninstallRequest request, string cliPath)
    {
        TerminalCommands.RequireFullPath(HostOs.Linux, cliPath, nameof(cliPath));
        return new ProcessStartSpec(Terminal,
            [
                .. LinuxTerminals.CommandPrefix(Terminal), cliPath,
                .. TerminalCommands.UninstallArguments(HostOs.Linux, request)
            ],
            ProcessStartSpec.NoEnvironment, request.Folder);
    }
}