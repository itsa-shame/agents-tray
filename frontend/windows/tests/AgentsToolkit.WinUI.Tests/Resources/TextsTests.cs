using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch.Configurations;
using AgentsToolkit.Domain.Launch.Telemetry;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Resources;

public class TextsTests
{
    [Fact]
    public void Session_counts_follow_each_language()
    {
        Assert.Equal("1 session", Texts.For(Language.En).SessionCount(1));
        Assert.Equal("3 sessions", Texts.For(Language.En).SessionCount(3));
        Assert.Equal("1 сессия", Texts.For(Language.Ru).SessionCount(1));
        Assert.Equal("3 сессии", Texts.For(Language.Ru).SessionCount(3));
        Assert.Equal("5 сессий", Texts.For(Language.Ru).SessionCount(5));
    }

    [Fact]
    public void Tooltip_mentions_working_sessions_only_when_there_are_any()
    {
        var en = Texts.For(Language.En);
        Assert.Equal("Agents · 2 sessions · 1 working", en.Tooltip(2, 1));
        Assert.Equal("Agents · 3 sessions · 1 working · 2 waiting for you", en.Tooltip(3, 1, 2));
        Assert.Equal("Agents · 1 session · 1 finished", en.Tooltip(1, 0, 0, 1));
        Assert.Equal("Agents · 2 sessions", en.Tooltip(2, 0));
        Assert.Equal("Agents · no active sessions", en.Tooltip(0, 0));
    }

    [Fact]
    public void Session_summary_names_working_and_idle_sessions_that_exist()
    {
        var en = Texts.For(Language.En);
        Assert.Equal("2 working · 1 idle", en.SessionSummary(2, 1));
        Assert.Equal("3 idle", en.SessionSummary(0, 3));
        Assert.Equal("2 working", en.SessionSummary(2, 0));
        Assert.Equal("", en.SessionSummary(0, 0));

        var ru = Texts.For(Language.Ru);
        Assert.Equal("1 работает · 3 ждут", ru.SessionSummary(1, 3));
        Assert.Equal("5 работают", ru.SessionSummary(5, 0));
        Assert.Equal("21 ждёт", ru.SessionSummary(0, 21));
    }

    [Fact]
    public void Hotkey_actions_have_names()
    {
        var en = Texts.For(Language.En);
        Assert.Equal("Open or close the card", en.HotkeyActionName(HotkeyAction.ToggleCard));
        Assert.Equal("New agent", en.HotkeyActionName(HotkeyAction.NewAgent));
        Assert.Equal("История сессий", Texts.For(Language.Ru).HotkeyActionName(HotkeyAction.History));
    }

    [Fact]
    public void Each_language_is_named_in_itself_and_listed_once()
    {
        Assert.Equal([Language.En, Language.Ru], LanguageCodes.All);
        Assert.Equal("English", Texts.For(Language.En).LanguageName);
        Assert.Equal("Русский", Texts.For(Language.Ru).LanguageName);
    }

    [Fact]
    public void Both_resource_files_hold_exactly_the_texts_the_app_has()
    {
        // Besides one text per property, the descriptions of the agents' known flags and variables, looked up by key.
        var flags = AgentKinds.All.SelectMany(agent => KnownFlags.For(agent).Select(flag => flag.HelpKey(agent))
            .Concat(KnownFlags.EnvironmentFor(agent).Select(variable => variable.HelpKey))
            .Concat(TrayVariables.For(agent, "").Select(variable => variable.HelpKey)))
            .Concat(TelemetrySwitches.All.Select(item => item.LabelKey));
        var properties = typeof(Texts).GetProperties().Where(p => p.PropertyType == typeof(string)).Select(p => p.Name)
            .Concat(flags).Distinct().Order().ToList();

        foreach (var language in LanguageCodes.All)
            Assert.Equal(properties, Texts.ResourceKeys(language).Order().ToList());
    }

    [Fact]
    public void Every_text_is_filled_in_both_languages()
    {
        foreach (var language in new[] { Language.En, Language.Ru })
        {
            var texts = Texts.For(language);
            foreach (var property in typeof(Texts).GetProperties().Where(p => p.PropertyType == typeof(string)))
            {
                var value = (string?)property.GetValue(texts);
                Assert.False(string.IsNullOrWhiteSpace(value), $"{language}: {property.Name}");
            }
        }
    }

    [Fact]
    public void Account_error_texts_exist_for_every_error()
    {
        var texts = Texts.For(Language.Ru);
        foreach (var error in Enum.GetValues<AccountError>())
            Assert.False(string.IsNullOrWhiteSpace(texts.ErrorText(error)));

        Assert.Equal("Основная", texts.AccountName(Account.Main(DateTimeOffset.UnixEpoch)));
        Assert.Equal("Work", texts.AccountName(new Account("work", "Work", false, DateTimeOffset.UnixEpoch)));
    }

    [Fact]
    public void Every_known_flag_and_variable_has_its_help_in_both_languages()
    {
        foreach (var language in LanguageCodes.All)
        {
            var texts = Texts.For(language);
            foreach (var agent in AgentKinds.All)
            {
                Assert.All(KnownFlags.For(agent),
                    flag => Assert.False(string.IsNullOrWhiteSpace(texts.FlagHelp(agent, flag))));
                Assert.All(KnownFlags.EnvironmentFor(agent),
                    variable => Assert.False(string.IsNullOrWhiteSpace(texts.EnvHelp(variable))));
            }
        }
    }

    [Fact]
    public void Every_tray_variable_is_explained_in_both_languages()
    {
        foreach (var agent in AgentKinds.All)
        foreach (var variable in TrayVariables.For(agent, "/data/codex/work"))
            Assert.All(LanguageCodes.All,
                language => Assert.False(string.IsNullOrWhiteSpace(Texts.For(language).TrayVariableHelp(variable))));
    }

    [Fact]
    public void The_state_s_texts_follow_its_language_at_once()
    {
        var state = new PublishedState(AppConfig.Defaults("/home/user"));
        Assert.Equal("Agents", state.Texts.AppTitle);

        state.Config = state.Config with { Language = Language.Ru };

        Assert.Equal("Агенты", state.Texts.AppTitle);
    }

    /// <summary>The settings as a backend published them.</summary>
    private sealed class PublishedState(AppConfig config) : IBackendState
    {
        public AppConfig Config { get; set; } = config;

        public AccountsState Accounts { get; } = AccountsState.Initial(DateTimeOffset.UnixEpoch);

        public IReadOnlyList<ServerSettings> Servers { get; } = [];

        public BackendInfo Info { get; } = new("/home/user/.local/share/AgentsToolkit", false);

        public event EventHandler? Changed
        {
            add { }
            remove { }
        }
    }
}