using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Tests.Agents;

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

    [Fact]
    public void Every_agent_has_a_stored_code_a_display_name_and_a_command_name()
    {
        Assert.Equal(["claude", "codex", "antigravity"], AgentKinds.All.Select(AgentKinds.Code));
        Assert.Equal(["Claude", "Codex", "Antigravity"], AgentKinds.All.Select(AgentKinds.DisplayName));
        Assert.Equal(["claude", "codex", "agy"], AgentKinds.All.Select(AgentKinds.CommandName));
    }
}