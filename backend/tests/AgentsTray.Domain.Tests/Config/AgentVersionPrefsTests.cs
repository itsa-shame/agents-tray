using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;

namespace AgentsTray.Domain.Tests.Config;

public class AgentVersionPrefsTests
{
    [Fact]
    public void An_entry_set_back_to_nothing_leaves_the_prefs()
    {
        var versions = AgentVersionPrefs.None
            .With(AgentKind.Codex, new AgentVersionPref(@"C:\tools\codex.exe", null))
            .With(AgentKind.Codex, AgentVersionPref.None);

        Assert.True(versions.IsEmpty);
        Assert.Equal(AgentVersionPrefs.None, versions);
    }
}
