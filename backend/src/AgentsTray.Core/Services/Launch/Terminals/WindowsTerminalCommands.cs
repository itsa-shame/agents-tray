using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Processes;

namespace AgentsTray.Core.Services.Launch.Terminals;

/// <summary>Windows Terminal: <c>wt.exe -w new new-tab -d &lt;folder&gt; &lt;cli&gt; run …</c>.</summary>
public sealed class WindowsTerminalCommands : ITerminalCommands
{
    public const string Terminal = "wt.exe";

    // wt.exe splits its command line into commands at ';' and has its own quoting.
    private static readonly char[] UnsafeChars = [';', '"'];

    public ProcessStartSpec ForAgent(LaunchRequest request, string cliPath, TerminalTarget target, ServerRun? server = null)
    {
        RequireSafePath(request.Folder, nameof(request));
        RequireSafePath(cliPath, nameof(cliPath));
        List<string> arguments =
        [
            .. WindowArguments(target), "new-tab", "-d", request.Folder, cliPath,
            .. TerminalCommands.RunArguments(HostOs.Windows, request, server)
        ];
        return new ProcessStartSpec(Terminal, arguments, ProcessStartSpec.NoEnvironment, null);
    }

    public ProcessStartSpec ForProgram(string program, string folder)
    {
        RequireSafePath(program, nameof(program));
        RequireSafePath(folder, nameof(folder));
        return new ProcessStartSpec(Terminal,
            [.. WindowArguments(TerminalTarget.NewWindow), "new-tab", "-d", folder, program],
            TerminalCommands.WithoutNvim, null);
    }

    /// <summary>Windows Terminal closes a tab whose command ended with 0, so the CLI runs setup-token and waits for Enter.</summary>
    public ProcessStartSpec ForSetupToken(string claudePath, string cliPath, string folder)
    {
        RequireSafePath(claudePath, nameof(claudePath));
        RequireSafePath(cliPath, nameof(cliPath));
        RequireSafePath(folder, nameof(folder));
        return new ProcessStartSpec(
            Terminal,
            [
                .. WindowArguments(TerminalTarget.NewWindow), "new-tab", "-d", folder, cliPath,
                .. TerminalCommands.SetupTokenArguments(HostOs.Windows, claudePath)
            ],
            ProcessStartSpec.NoEnvironment, null);
    }

    public ProcessStartSpec ForSwitch(SwitchRequest request, string cliPath)
    {
        RequireSafePath(cliPath, nameof(cliPath));
        RequireSafePath(request.Install, nameof(request));
        RequireSafePath(request.Folder, nameof(request));
        return new ProcessStartSpec(
            Terminal,
            [
                .. WindowArguments(TerminalTarget.NewWindow), "new-tab", "-d", request.Folder, cliPath,
                .. TerminalCommands.SwitchArguments(HostOs.Windows, request)
            ],
            ProcessStartSpec.NoEnvironment, null);
    }

    public ProcessStartSpec ForInstall(InstallRequest request, string cliPath)
    {
        RequireSafePath(cliPath, nameof(cliPath));
        RequireSafePath(request.Folder, nameof(request));
        return new ProcessStartSpec(
            Terminal,
            [
                .. WindowArguments(TerminalTarget.NewWindow), "new-tab", "-d", request.Folder, cliPath,
                .. TerminalCommands.InstallArguments(HostOs.Windows, request)
            ],
            ProcessStartSpec.NoEnvironment, null);
    }

    public ProcessStartSpec ForUninstall(UninstallRequest request, string cliPath)
    {
        RequireSafePath(cliPath, nameof(cliPath));
        RequireSafePath(request.Install, nameof(request));
        RequireSafePath(request.Folder, nameof(request));
        return new ProcessStartSpec(
            Terminal,
            [
                .. WindowArguments(TerminalTarget.NewWindow), "new-tab", "-d", request.Folder, cliPath,
                .. TerminalCommands.UninstallArguments(HostOs.Windows, request)
            ],
            ProcessStartSpec.NoEnvironment, null);
    }

    public ProcessStartSpec ForCommand(string program, IReadOnlyList<string> arguments, string folder, bool keepWindow)
    {
        RequireSafePath(program, nameof(program));
        RequireSafePath(folder, nameof(folder));
        if (arguments.Any(argument => argument.IndexOfAny(UnsafeChars) >= 0))
            throw new ArgumentException("An argument Windows Terminal cannot take (';' or '\"').", nameof(arguments));

        return new ProcessStartSpec(Terminal,
            [.. WindowArguments(TerminalTarget.NewWindow), "new-tab", "-d", folder, program, .. arguments],
            ProcessStartSpec.NoEnvironment, null);
    }

    private static string[] WindowArguments(TerminalTarget target)
    {
        return target == TerminalTarget.NewTab ? ["-w", "0"] : ["-w", "new"];
    }

    private static void RequireSafePath(string path, string parameter)
    {
        if (!Host.IsFullPath(HostOs.Windows, path) || path.IndexOfAny(UnsafeChars) >= 0)
            throw new ArgumentException($"Not a full path Windows Terminal can take: {path}", parameter);
    }
}