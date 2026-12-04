using AgentsTray.Core.Services.Installations.Models;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Tests.Services.Installations;

public class VersionsSnapshotTests
{
    [Fact]
    public void Applied_freezes_change_only_their_agents_and_keep_the_places()
    {
        var snapshot = new VersionsSnapshot([], new Dictionary<AgentKind, FreezeState>
        {
            [AgentKind.Claude] = new(true, ["settings.json"]),
            [AgentKind.Antigravity] = new(false, [@"HKCU\Environment"])
        });

        var applied = snapshot.WithFreezes(new Dictionary<AgentKind, bool>
            { [AgentKind.Antigravity] = true, [AgentKind.Codex] = true });

        Assert.Equal(new FreezeState(true, [@"HKCU\Environment"]).IsFrozen,
            applied.FreezeOf(AgentKind.Antigravity).IsFrozen);
        Assert.Equal([@"HKCU\Environment"], applied.FreezeOf(AgentKind.Antigravity).Places);
        Assert.True(applied.FreezeOf(AgentKind.Claude).IsFrozen);
        Assert.True(applied.FreezeOf(AgentKind.Codex).IsFrozen);
        Assert.False(snapshot.FreezeOf(AgentKind.Antigravity).IsFrozen);
    }

    [Fact]
    public void Log_lines_name_every_install_or_say_not_installed()
    {
        var install = new AgentInstall(AgentKind.Codex, InstallMethod.Npm, "/usr/local/bin/codex", "0.172.0");
        var snapshot = new VersionsSnapshot(
            [new AgentInstalls(AgentKind.Codex, [install], null), AgentInstalls.None(AgentKind.Antigravity)],
            new Dictionary<AgentKind, FreezeState>());

        Assert.Equal(["codex: Npm 0.172.0 /usr/local/bin/codex", "antigravity: not installed"], snapshot.LogLines());
    }
}