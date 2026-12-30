using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Settings;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Config.Tokens;
using AgentsToolkit.Domain.Sessions;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Core.Tests.Services.Settings;

public class SettingsServiceTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    private static (SettingsService Service, AppState State, CountingStore Store) Make(bool failing = false)
    {
        var store = new CountingStore(failing);
        var state = new AppState(new AppPaths(Path.Combine(Path.GetTempPath(), "att-unused")),
            AppConfig.Defaults("/home/user"), AccountsState.Initial(Now), store);
        return (new SettingsService(state, NullLogger<SettingsService>.Instance), state, store);
    }

    [Fact]
    public void A_change_is_saved_then_published_and_one_that_changes_nothing_is_not_saved()
    {
        var (service, state, store) = Make();
        var published = 0;
        state.Changed += (_, _) => published++;

        service.SetLanguage(Language.Ru);
        service.SetLanguage(Language.Ru);
        service.SetDefaultAgent(state.Config.DefaultAgent);

        Assert.Equal(Language.Ru, service.Config.Language);
        Assert.Equal(1, store.Saves);
        Assert.Equal(1, published);
    }

    [Fact]
    public void Shared_memory_is_off_at_first_and_saved_when_switched()
    {
        var (service, _, store) = Make();

        Assert.False(service.Config.SharedMemory);
        service.SetSharedMemory(true);
        service.SetSharedMemory(true);

        Assert.True(service.Config.SharedMemory);
        Assert.Equal(1, store.Saves);
    }

    [Fact]
    public void A_new_token_gets_its_text_when_it_is_saved_and_only_for_subscriptions_there_are()
    {
        var (service, _, _) = Make();
        var token = new AgentToken("t1", "Work", new AgentSessions(true, false), ["main", "gone"]);

        service.Apply(new SettingsDraft(AgentTokens: new AgentTokens([token])));
        var text = service.Config.AgentTokenSecrets.Of("t1");
        service.Apply(new SettingsDraft(AgentTokens: new AgentTokens([token with { Name = "Renamed" }])));

        Assert.NotNull(text);
        Assert.Equal(text, service.Config.AgentTokenSecrets.Of("t1"));
        Assert.Equal(["main"], service.Config.AgentTokens.Items[0].Subscriptions);

        service.Apply(new SettingsDraft(AgentTokens: AgentTokens.None));
        Assert.Null(service.Config.AgentTokenSecrets.Match(text));
    }

    [Fact]
    public void A_change_that_cannot_be_saved_is_thrown_and_the_settings_stay()
    {
        var (service, state, _) = Make(true);
        var before = state.Config;

        Assert.Throws<IOException>(() => service.SetDefaultAgent(AgentKind.Codex));

        Assert.Same(before, service.Config);
    }

    [Fact]
    public void A_recent_session_is_pinned_then_unpinned()
    {
        var (service, _, store) = Make();
        var session = new RecentSession("abc", "Release notes", "/home/user/site", Now);

        service.TogglePinnedSession(session);
        var pinned = service.Config.PinnedSessions.Contains("abc");
        service.TogglePinnedSession(session);

        Assert.True(pinned);
        Assert.False(service.Config.PinnedSessions.Contains("abc"));
        Assert.Equal(2, store.Saves);
    }

    private sealed class CountingStore(bool failing) : ISettingsStore
    {
        public int Saves { get; private set; }

        public void Save(AppConfig config)
        {
            if (failing) throw new IOException("disk full");

            Saves++;
        }

        public void Save(AccountsState accounts)
        {
            if (failing) throw new IOException("disk full");
        }
    }
}