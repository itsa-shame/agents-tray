using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.ServerSessions;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Tests.Services.ServerSessions;

public sealed class AttachCommandsTests
{
    private const string Launch = "0123456789abcdef0123456789abcdef";

    private static readonly RunRequest Codex =
        new(AgentKind.Codex, "team", "11111111-2222-4333-8444-555555555555", "/home/user/Projects/site", false, "review");

    [Fact]
    public void A_new_launch_s_ssh_runs_the_server_s_attach_creating_the_session_in_the_folder_s_copy()
    {
        var command = AttachCommands.ForSsh(Launch, "/home/agents-tray/projects/site-0a1b2c3d", Codex);

        Assert.Equal(
            "exec '.local/lib/agents-tray/current/agents-tray-cli' 'attach' '" + Launch +
            "' '--new' '--cwd' '/home/agents-tray/projects/site-0a1b2c3d' '--agent' 'codex' '--account' 'team' " +
            "'--config' 'review' '--resume' '11111111-2222-4333-8444-555555555555'",
            command.Text);
    }

    [Fact]
    public void Attaching_again_creates_nothing()
    {
        var command = AttachCommands.ForSsh(Launch, null, Codex with { ConfigId = null, ResumeId = null });

        Assert.Equal(
            "exec '.local/lib/agents-tray/current/agents-tray-cli' 'attach' '" + Launch +
            "' '--agent' 'codex' '--account' 'team'",
            command.Text);
    }

    [Fact]
    public void The_session_s_program_is_the_server_s_run_naming_its_launch()
    {
        var run = AttachCommands.ServerRun("/home/agents-tray/.local/lib/agents-tray/current/agents-tray-cli", Launch,
            "/home/agents-tray/projects/site-0a1b2c3d", Codex with { ResumeId = null });

        Assert.Equal(
            [
                "/home/agents-tray/.local/lib/agents-tray/current/agents-tray-cli", "run", "--cwd",
                "/home/agents-tray/projects/site-0a1b2c3d", "--agent", "codex", "--account", "team", "--config", "review",
                AttachCommands.ServerLaunchOption, Launch
            ],
            run);
    }
}
