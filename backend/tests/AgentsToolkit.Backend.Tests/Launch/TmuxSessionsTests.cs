using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Processes;
using AgentsToolkit.MachineHost.Launch;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Backend.Tests.Launch;

/// <summary>A server's sessions for agents, up to the CLI that makes the tmux session.</summary>
public sealed class TmuxSessionsTests : IDisposable
{
    private const string Ticket = "0123456789abcdef0123456789abcdef";

    private readonly string _folder = Directory.CreateTempSubdirectory("at-tmux-").FullName;

    public TmuxSessionsTests()
    {
        foreach (var name in new[] { "claude", "claude.exe" }) File.WriteAllText(Path.Combine(_folder, name), "");
    }

    public void Dispose()
    {
        Directory.Delete(_folder, true);
    }

    [Fact]
    public async Task A_folder_that_is_not_there_makes_no_session()
    {
        var commands = new Recording(new CommandResult(0, "", ""));
        var gone = Path.Combine(_folder, "gone");

        Assert.Equal(new LaunchOutcome.FolderMissing(gone), await OpenAsync(commands, gone));
        Assert.Empty(commands.Lines);
    }

    [Fact]
    public async Task The_cli_makes_the_session_under_the_ticket()
    {
        var commands = new Recording(new CommandResult(0, "", ""));

        Assert.Equal(new LaunchOutcome.Started(Ticket), await OpenAsync(commands, _folder));
        Assert.Equal(
            $"/cli attach {Ticket} --new --detached --cwd {_folder} --agent claude --account work --config review",
            Assert.Single(commands.Lines));
    }

    [Fact]
    public async Task What_the_cli_said_comes_back_when_there_is_no_session()
    {
        var commands = new Recording(new CommandResult(1, "", "agents-toolkit: tmux did not answer\r\n"));

        Assert.Equal(new LaunchOutcome.Failed("agents-toolkit: tmux did not answer"), await OpenAsync(commands, _folder));
    }

    private Task<LaunchOutcome> OpenAsync(ICommandRunner commands, string folder)
    {
        var agents = AgentsService.For(AgentMachine.Current() with { PathVariable = _folder }, new ClaudePaths(_folder),
            new CodexPaths(_folder), new AntigravityPaths(_folder));
        var sessions = new TmuxSessions(agents, "/cli", commands, NullLogger<TmuxSessions>.Instance);
        return sessions.OpenAsync(new LaunchRequest(folder, "work", null, ConfigId: "review") { Ticket = Ticket });
    }

    private sealed class Recording(CommandResult answer) : ICommandRunner
    {
        public List<string> Lines { get; } = [];

        public CommandResult Run(ProcessStartSpec spec, string? input = null)
        {
            Lines.Add(spec.FileName + " " + string.Join(' ', spec.Arguments));
            return answer;
        }
    }
}
