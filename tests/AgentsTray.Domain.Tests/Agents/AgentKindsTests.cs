using AgentsTray.Domain.Agents;

namespace AgentsTray.Domain.Tests.Agents;

public sealed class AgentKindsTests
{
    [Theory]
    [InlineData(AgentKind.Codex, new[] { AgentKind.Claude, AgentKind.Codex }, AgentKind.Codex)]
    [InlineData(AgentKind.Claude, new[] { AgentKind.Codex, AgentKind.Antigravity }, AgentKind.Codex)]
    [InlineData(AgentKind.Codex, new[] { AgentKind.Antigravity }, AgentKind.Antigravity)]
    [InlineData(AgentKind.Antigravity, new AgentKind[0], AgentKind.Antigravity)]
    public void The_launch_default_is_the_chosen_agent_while_installed_else_the_first_installed_one(AgentKind chosen,
        AgentKind[] installed,
        AgentKind expected)
    {
        Assert.Equal(expected, AgentKinds.LaunchDefault(chosen, installed));
    }
}