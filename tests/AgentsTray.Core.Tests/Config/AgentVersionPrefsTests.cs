using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.Text;

namespace AgentsTray.Core.Tests.Config;

[Trait("Paths", "Windows")]
public class AgentVersionPrefsTests
{
    private static readonly AppConfig Defaults = new(Language.En, @"D:\Projects", TerminalTarget.NewWindow);

    [Fact]
    public void The_chosen_install_and_the_pinned_version_are_saved_per_agent_and_left_out_when_empty()
    {
        using var dir = new TempDir();
        var path = dir.Combine("config.json");
        var store = new AppConfigStore(path);
        var versions = AgentVersionPrefs.None
            .With(AgentKind.Claude, new AgentVersionPref(@"C:\Users\user\.local\bin\claude.exe", "2.1.330"))
            .With(AgentKind.Antigravity, new AgentVersionPref(null, "1.5.18"));

        store.Save(Defaults with { Versions = versions });

        Assert.Equal(versions, store.Load(Defaults).Versions);
        Assert.Contains("\"versions\"", File.ReadAllText(path));
        Assert.Contains("\"pinned\": \"2.1.330\"", File.ReadAllText(path));

        store.Save(Defaults);
        Assert.DoesNotContain("versions", File.ReadAllText(path));
        Assert.True(store.Load(Defaults).Versions.IsEmpty);
    }

    [Fact]
    public void Bad_entries_are_dropped_one_by_one()
    {
        using var dir = new TempDir();
        var path = dir.Combine("config.json");
        File.WriteAllText(path, """
                                {"versions": {
                                  "claude": {"install": "relative\\claude.exe", "pinned": "2.1.330"},
                                  "codex": {"install": "C:\\tools\\codex.exe", "pinned": "latest"},
                                  "gemini": {"pinned": "1.0.0"},
                                  "antigravity": "not an object"
                                }}
                                """);

        var versions = new AppConfigStore(path).Load(Defaults).Versions;

        Assert.Equal(new AgentVersionPref(null, "2.1.330"), versions.For(AgentKind.Claude));
        Assert.Equal(new AgentVersionPref(@"C:\tools\codex.exe", null), versions.For(AgentKind.Codex));
        Assert.Equal(AgentVersionPref.None, versions.For(AgentKind.Antigravity));
    }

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