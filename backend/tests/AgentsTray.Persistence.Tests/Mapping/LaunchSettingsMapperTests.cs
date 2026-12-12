using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using AgentsTray.Persistence.Mapping;

namespace AgentsTray.Persistence.Tests.Mapping;

public class LaunchSettingsMapperTests
{
    private static readonly DateTimeOffset Now = SampleLaunch.Created;
    private static readonly AppConfig Defaults = AppConfig.Defaults(Path.GetTempPath());

    public static TheoryData<LaunchQuery> Queries => new()
    {
        SampleLaunch.CodexQuery,
        new LaunchQuery(AgentKind.Codex, "codex", null),
        new LaunchQuery(AgentKind.Claude, "team", null),
        new LaunchQuery(AgentKind.Claude, "main", LaunchPresets.All.For(AgentKind.Claude).Items[0].Id),
        new LaunchQuery(AgentKind.Antigravity, "gone", "gone"),
        new LaunchQuery(AgentKind.Claude, "work", null)
    };

    [Theory]
    [MemberData(nameof(Queries))]
    public void The_app_answers_what_the_database_holds(LaunchQuery query)
    {
        using var db = new TestDatabase();
        var config = Defaults with
        {
            Versions = Defaults.Versions.With(AgentKind.Codex, new AgentVersionPref(SampleLaunch.Install, "1.2.3")),
            LaunchConfigs = Defaults.LaunchConfigs.With(AgentKind.Codex,
                new AgentLaunchConfigs([SampleLaunch.Plan, SampleLaunch.Review], "plan")),
            Telemetry = new TelemetryChoices(["claude-error-reports"])
        };
        var team = new Account("team", "Team", false, "protected-token", Now);
        var accounts = AccountsState.Initial(Now) with
        {
            Accounts = [.. AccountsState.Initial(Now).Accounts, team, SampleLaunch.CodexWork]
        };
        db.Commit(work =>
        {
            AppConfigMapper.Write(work, config);
            AccountsMapper.Write(work, accounts);
        });

        // The app's state is what it read at its start.
        var inUse = LaunchSettings.From(query, AppStorage.ReadConfig(db.Factory, Defaults),
            AppStorage.ReadAccounts(db.Factory, Now));
        var stored = db.Read(work => LaunchSettingsMapper.Read(work, query));

        Assert.Equal(inUse, stored);
    }

    [Fact]
    public void A_launch_reads_only_what_it_asked_for()
    {
        using var db = new TestDatabase();
        db.Commit(work => AccountsMapper.Write(work, AccountsState.Initial(Now) with
        {
            Accounts = [.. AccountsState.Initial(Now).Accounts, SampleLaunch.CodexWork]
        }));

        var plain = db.Read(work => LaunchSettingsMapper.Read(work, SampleLaunch.CodexQuery with { ConfigId = null }));
        var withConfig = db.Read(work => LaunchSettingsMapper.Read(work, SampleLaunch.CodexQuery));

        Assert.Equal(new LaunchSettings(AgentVersionPref.None, SampleLaunch.CodexWork, null), plain);
        Assert.Equal(LaunchPresets.All.For(AgentKind.Codex).Items, withConfig.Configs);
    }
}
