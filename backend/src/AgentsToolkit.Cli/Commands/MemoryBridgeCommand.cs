using System.ComponentModel;
using System.Diagnostics;
using AgentsToolkit.Cli.Bridge;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Memory.Browse;
using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Agents;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Commands;

/// <summary>
///     The shared memory's MCP server as an agent starts it (docs/memory-browser/PLAN.md): runs the store's own bridge
///     and carries its input and output line by line, unchanged. A page the agent writes is recorded with the agent, its
///     subscription and its session, which the store does not keep. Its stdout is the protocol's and nothing else; a
///     record that cannot be written is logged and never disturbs the agent.
/// </summary>
internal sealed class MemoryBridgeCommand(AppPaths paths) : Command
{
    private const string AgentOption = "--agent";
    private const string AccountOption = "--account";

    /// <summary>Where Claude Code tells its MCP servers the session; the other agents tell none.</summary>
    private const string SessionVariable = "CLAUDE_CODE_SESSION_ID";

    public override string Name => "memory-bridge";

    public override string Usage =>
        """
        memory-bridge --agent claude|codex|antigravity [--account <id>] -- <the store's program and its arguments>
            The shared memory's MCP server in an agent's settings: runs the store's bridge and records which agent and
            subscription wrote a page.
        """;

    public override CommandWindow Window => CommandWindow.None;

    protected override IReadOnlyCollection<string> Options => [AgentOption, AccountOption];

    protected override bool Passes => true;

    protected override async Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var agent = arguments.Agent();
        var account = arguments.Optional(AccountOption, Ids.IsAccountId, "a subscription's id");
        if (arguments.Passed.Count == 0)
            throw new CommandFailure($"{Name}: no program after --.", ExitCodes.Usage);

        using var bridge = Start(arguments.Passed[0], arguments.Passed.Skip(1));
        var recorder = new MemoryWriteRecorder(new MemoryWriteJournal(paths.MemoryDir), agent, account,
            agent == AgentKind.Claude ? Environment.GetEnvironmentVariable(SessionVariable) : null, logger);
        await using var input = Console.OpenStandardInput();
        await using var output = Console.OpenStandardOutput();
        await BridgePipe.RunAsync(input, output, bridge.StandardInput.BaseStream, bridge.StandardOutput.BaseStream,
            recorder, logger);
        await bridge.WaitForExitAsync();
        return bridge.ExitCode;
    }

    /// <summary>The store's bridge with its input and output here; its error output stays the agent's to see.</summary>
    private static Process Start(string program, IEnumerable<string> arguments)
    {
        var info = new ProcessStartInfo(program)
            { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        try
        {
            return Process.Start(info) ?? throw new CommandFailure($"Could not start {program}.");
        }
        catch (Win32Exception error)
        {
            throw new CommandFailure($"Could not start {program}: {error.Message}", cause: error);
        }
    }
}
