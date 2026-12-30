using AgentsToolkit.Core.Services.Launch.Run;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Tests.Services.Launch;

public class ServerAgentNotesTests
{
    private static readonly ServerAgentNotes Narrow = new("/home/agents-toolkit", false);
    private static readonly ServerAgentNotes Root = new("/home/agents-toolkit", true);

    [Fact]
    public void The_block_names_the_helper_s_packages_and_says_whether_sudo_takes_no_password()
    {
        Assert.StartsWith(ServerAgentNotes.Begin + "\n", Narrow.Block);
        Assert.EndsWith(ServerAgentNotes.End + "\n", Narrow.Block);
        Assert.Contains($"`sudo {ServerAgentNotes.Helper} packages <name>...`", Narrow.Block);
        Assert.Contains("asks for a password nobody can type", Narrow.Block);
        Assert.Contains("`sudo` takes no password here", Root.Block);
    }

    [Fact]
    public void The_block_holds_two_rules_and_nothing_about_who_set_the_server_up()
    {
        var lines = Narrow.Block.TrimEnd('\n').Split('\n');

        Assert.Equal(6, lines.Length);
        Assert.Equal("## System packages and root", lines[1]);
        Assert.Equal(2, lines.Count(line => line.StartsWith("- ", StringComparison.Ordinal)));
        Assert.Equal("<!-- managed block: begin -->", lines[0]);
        Assert.Equal("<!-- managed block: end -->", lines[^1]);
        // The tray is named only where the agent needs it: in the helper's path.
        Assert.DoesNotContain("Agents Toolkit", Narrow.Block, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(2, Narrow.Block.Split("agents-toolkit").Length - 1);
        Assert.DoesNotContain("account", Root.Block, StringComparison.Ordinal);
    }

    [Fact]
    public void A_block_an_earlier_build_wrote_is_replaced_not_joined()
    {
        var earlier = "# My rules\n\n" +
                      "<!-- agents-tray: begin (written by Agents Toolkit at each launch; edits here are replaced) -->\n" +
                      "## This server\n\nYou run as the account `agents-toolkit`.\n" +
                      "<!-- agents-tray: end -->\n\nMore of mine.\n";

        var written = ServerAgentNotes.With(earlier, Narrow.Block);

        Assert.Equal("# My rules\n\n" + Narrow.Block + "\nMore of mine.\n", written);
        Assert.Equal(written, ServerAgentNotes.With(written, Narrow.Block));
    }

    [Fact]
    public void The_block_goes_alone_into_no_file_after_the_rest_of_one_and_in_place_of_its_old_self()
    {
        var mine = "# My rules\n\nUse tabs.\n";

        Assert.Equal(Narrow.Block, ServerAgentNotes.With(null, Narrow.Block));
        Assert.Equal(mine + "\n" + Narrow.Block, ServerAgentNotes.With(mine, Narrow.Block));
        Assert.Equal("Use tabs.\n\n" + Narrow.Block, ServerAgentNotes.With("Use tabs.", Narrow.Block));

        var written = ServerAgentNotes.With(mine, Narrow.Block) + "\nMore of mine.\n";
        Assert.Equal(mine + "\n" + Root.Block + "\nMore of mine.\n", ServerAgentNotes.With(written, Root.Block));
        Assert.Equal(written, ServerAgentNotes.With(written, Narrow.Block));
    }

    [Theory]
    [InlineData(AgentKind.Claude, null, "/home/agents-toolkit/.claude/CLAUDE.md")]
    [InlineData(AgentKind.Codex, null, "/home/agents-toolkit/.codex/AGENTS.md")]
    [InlineData(AgentKind.Codex, "/home/agents-toolkit/.local/share/AgentsToolkit/codex/work", "/home/agents-toolkit/.local/share/AgentsToolkit/codex/work/AGENTS.md")]
    [InlineData(AgentKind.Antigravity, null, "/home/agents-toolkit/.gemini/GEMINI.md")]
    public void Each_agent_reads_its_own_instructions_file(AgentKind agent, string? folder, string file)
    {
        Assert.Equal(file, Narrow.FileFor(agent, folder).Replace('\\', '/'));
    }

    [Fact]
    public void Only_codex_gets_a_configuration_of_its_own_its_sandbox_with_requests()
    {
        var codex = ServerAgentNotes.DefaultConfig(AgentKind.Codex);

        Assert.NotNull(codex);
        Assert.Equal(ServerAgentNotes.CodexPreset, codex.Id);
        Assert.Contains(codex.Arguments, argument => argument is { Flag: "--sandbox", Value: "workspace-write" });
        Assert.Contains(codex.Arguments, argument => argument is { Flag: "--ask-for-approval", Value: "on-request" });
        Assert.Null(ServerAgentNotes.DefaultConfig(AgentKind.Claude));
        Assert.Null(ServerAgentNotes.DefaultConfig(AgentKind.Antigravity));
    }
}
