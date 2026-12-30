using AgentsToolkit.Cli.Runner.Unix.Pty;
using AgentsToolkit.Domain.Processes;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Commands;

/// <summary>What <c>run</c> starts for an agent on a pseudo terminal of its own (<see cref="PtyChild" />): it becomes the agent.</summary>
internal sealed class PtyChildCommand : Command
{
    private const string TerminalOption = "--terminal";

    public override string Name => "pty-child";

    public override string Usage =>
        """
        pty-child --terminal <path> -- <program> [<arguments>]
            Used by run on macOS and Linux: becomes the program on that terminal, in a session of its own.
        """;

    public override CommandWindow Window => CommandWindow.None;

    protected override IReadOnlyCollection<string> Options => [TerminalOption];

    protected override bool Passes => true;

    /// <summary>The spec's program behind this command, on <paramref name="terminal" />.</summary>
    /// <param name="process">The CLI's process; null = this one's.</param>
    public static ProcessStartSpec Wrap(ProcessStartSpec spec, string terminal, string? process = null)
    {
        // The CLI's own executable; under the dotnet host (a test) its assembly comes first.
        var host = process ?? Environment.ProcessPath ?? throw new CommandFailure("The CLI's own path is not known.");
        string[] self = Path.GetFileNameWithoutExtension(host) == "dotnet"
            ? [Path.Combine(AppContext.BaseDirectory, "agents-toolkit-cli.dll")]
            : [];
        return spec with
        {
            FileName = host,
            Arguments = [.. self, "pty-child", TerminalOption, terminal, "--", spec.FileName, .. spec.Arguments]
        };
    }

    protected override Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        if (OperatingSystem.IsWindows()) throw new CommandFailure($"{Name} is not for Windows.", ExitCodes.Usage);

        var terminal = arguments.Optional(TerminalOption, path => path.StartsWith("/dev/", StringComparison.Ordinal),
            "a terminal's path") ?? throw arguments.BadValue(TerminalOption, "a terminal's path");
        if (arguments.Passed.Count == 0) throw new CommandFailure($"{Name}: no program after --.", ExitCodes.Usage);

        throw new CommandFailure("The agent did not start: " + PtyChild.Become(terminal, arguments.Passed));
    }
}
