using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.ServerSessions;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Tests.Services.ServerSessions;

public sealed class AttachCommandsTests
{
    private const string Launch = "0123456789abcdef0123456789abcdef";

    private static readonly RunRequest Codex =
        new(AgentKind.Codex, "team", "11111111-2222-4333-8444-555555555555", "/home/user/Projects/site", false, "review");

    [Fact]
    public void A_new_launch_s_ssh_runs_the_server_s_attach_creating_the_session_in_the_folder_s_copy()
    {
        var command = AttachCommands.ForSsh(Launch, "/home/agents-toolkit/projects/site-0a1b2c3d", Codex, false);

        Assert.Equal(
            "exec '.local/lib/agents-toolkit/current/agents-toolkit-cli' 'attach' '" + Launch +
            "' '--new' '--cwd' '/home/agents-toolkit/projects/site-0a1b2c3d' '--agent' 'codex' '--account' 'team' " +
            "'--config' 'review' '--resume' '11111111-2222-4333-8444-555555555555'",
            command.Text);
    }

    [Fact]
    public void Attaching_again_creates_nothing()
    {
        var command = AttachCommands.ForSsh(Launch, null, Codex with { ConfigId = null, ResumeId = null }, false);

        Assert.Equal(
            "exec '.local/lib/agents-toolkit/current/agents-toolkit-cli' 'attach' '" + Launch +
            "' '--agent' 'codex' '--account' 'team'",
            command.Text);
    }

    [Fact]
    public void A_terminal_that_draws_styled_underlines_is_told_right_after_the_launch()
    {
        var created = AttachCommands.ForSsh(Launch, "/home/agents-toolkit/projects/site-0a1b2c3d",
            Codex with { ConfigId = null, ResumeId = null }, true);
        var attached = AttachCommands.ForSsh(Launch, null, Codex with { ConfigId = null, ResumeId = null }, true);

        Assert.Equal(
            "exec '.local/lib/agents-toolkit/current/agents-toolkit-cli' 'attach' '" + Launch +
            "' '--styled-underlines' '--new' '--cwd' '/home/agents-toolkit/projects/site-0a1b2c3d' '--agent' 'codex' " +
            "'--account' 'team'",
            created.Text);
        Assert.Equal(
            "exec '.local/lib/agents-toolkit/current/agents-toolkit-cli' 'attach' '" + Launch +
            "' '--styled-underlines' '--agent' 'codex' '--account' 'team'",
            attached.Text);
    }

    [Fact]
    public void An_agent_s_session_is_made_detached_and_its_run_carries_the_launch_as_its_ticket()
    {
        var plain = Codex with { ResumeId = null };
        var made = AttachCommands.Detached("/cli", Launch, plain);
        var run = AttachCommands.ServerRun("/cli", Launch, plain.Folder, plain, true);

        Assert.Equal(
            $"attach {Launch} --new --detached --cwd /home/user/Projects/site --agent codex --account team --config review",
            string.Join(' ', made.Arguments));
        Assert.Equal(["--server-launch", Launch, "--ticket", Launch], run.Skip(run.Count - 4));
    }

    [Fact]
    public void The_session_s_program_is_the_server_s_run_naming_its_launch()
    {
        var run = AttachCommands.ServerRun("/home/agents-toolkit/.local/lib/agents-toolkit/current/agents-toolkit-cli", Launch,
            "/home/agents-toolkit/projects/site-0a1b2c3d", Codex with { ResumeId = null });

        Assert.Equal(
            [
                "/home/agents-toolkit/.local/lib/agents-toolkit/current/agents-toolkit-cli", "run", "--cwd",
                "/home/agents-toolkit/projects/site-0a1b2c3d", "--agent", "codex", "--account", "team", "--config", "review",
                AttachCommands.ServerLaunchOption, Launch
            ],
            run);
    }
}
