using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Tests.Services.Agents;

public class AgentsServiceTests
{
    [Fact]
    public void Holds_one_agent_of_every_kind_in_the_kinds_order()
    {
        var agents = AgentsService.Default();

        Assert.Equal(AgentKinds.All, agents.All.Select(agent => agent.Kind));
        Assert.All(AgentKinds.All, kind => Assert.Equal(kind, agents.Find(kind).Kind));
    }

    [Fact]
    public void Each_agent_is_also_at_hand_with_its_own_type()
    {
        var agents = AgentsService.Default();

        Assert.Same(agents.Claude, agents.Find(AgentKind.Claude));
        Assert.Same(agents.Codex, agents.Find(AgentKind.Codex));
        Assert.Same(agents.Antigravity, agents.Find(AgentKind.Antigravity));
    }

    [Fact]
    public void Command_names_are_what_the_user_types()
    {
        Assert.Equal(["claude", "codex", "agy"], AgentsService.Default().All.Select(agent => agent.CommandName));
    }
}