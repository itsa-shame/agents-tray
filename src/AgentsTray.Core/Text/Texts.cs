using AgentsTray.Core.Accounts;

namespace AgentsTray.Core.Text;

/// <summary>Every text the app shows. English is the default; Russian is the alternative.</summary>
public sealed partial class Texts
{
    public static Texts For(Language language) => language == Language.Ru ? Russian : English;

    public required Language Language { get; init; }

    // Card and tray.
    public required string AppTitle { get; init; }
    public required string NewAgent { get; init; }
    public required string NewAgentIn { get; init; }
    public required string ChooseFolder { get; init; }
    public required string DefaultFolderMenu { get; init; }
    public required string LastUsedFolder { get; init; }
    public required string AlwaysFolder { get; init; }

    // Settings.
    public required string Settings { get; init; }
    public required string SettingsMenu { get; init; }
    public required string SettingsSearch { get; init; }
    public required string SettingsNothingFound { get; init; }
    public required string SettingsGeneral { get; init; }
    public required string SettingsAgents { get; init; }
    public required string SettingsFolders { get; init; }
    public required string SettingsTerminal { get; init; }
    public required string DataFolder { get; init; }
    public required string DataFolderHelp { get; init; }
    public required string OpenButton { get; init; }
    public required string WindowsTerminal { get; init; }
    public required string TerminalHelp { get; init; }
    public required string TerminalNewWindow { get; init; }
    public required string TerminalNewTab { get; init; }
    public required string SubscriptionsHelp { get; init; }
    public required string AddClaudeSubscription { get; init; }
    public required string RenameAccount { get; init; }
    public required string SaveButton { get; init; }
    public required string SignIn { get; init; }
    public required string SignedIn { get; init; }
    public required string NotSignedIn { get; init; }
    public required string HotkeysTitle { get; init; }
    public required string HotkeysHelp { get; init; }
    public required string HotkeyToggleCard { get; init; }
    public required string HotkeyHistory { get; init; }
    public required string HotkeyNotSet { get; init; }
    public required string HotkeyRecording { get; init; }
    public required string HotkeyClear { get; init; }
    public required string HotkeyTaken { get; init; }
    public required string HotkeyNeedsModifier { get; init; }

    /// <summary>"Already used for “{0}”": {0} is the other action.</summary>
    public required string HotkeyUsedFor { get; init; }
    public required string Subscriptions { get; init; }
    public required string AddSubscription { get; init; }
    public required string MainAccountName { get; init; }
    public required string TokenBadge { get; init; }
    public required string DefaultBadge { get; init; }
    public required string RemoveAccount { get; init; }
    public required string FiveHourLimit { get; init; }
    public required string WeeklyLimit { get; init; }
    public required string MonthlyLimit { get; init; }
    public required string ResetsIn { get; init; }
    public required string WindowReset { get; init; }
    public required string NoUsageYet { get; init; }
    public required string NoAgyDataYet { get; init; }
    public required string UpdatedAgo { get; init; }
    public required string ActiveSessions { get; init; }
    public required string NoSessions { get; init; }
    public required string NoSessionsShort { get; init; }
    public required string Working { get; init; }
    public required string Idle { get; init; }
    public required string Waiting { get; init; }
    public required string Running { get; init; }
    public required string TokensOf { get; init; }
    public required string NoContext { get; init; }
    public required string RecentSessions { get; init; }
    public required string Resume { get; init; }
    public required string Ago { get; init; }
    public required string GoToWindow { get; init; }
    public required string OpenFolder { get; init; }
    public required string StopSession { get; init; }
    public required string StopTitle { get; init; }
    public required string StopText { get; init; }
    public required string Cancel { get; init; }
    public required string ReadError { get; init; }
    public required string LaunchError { get; init; }
    public required string ActionError { get; init; }
    public required string WindowNotFound { get; init; }
    public required string ClaudeNotFound { get; init; }
    public required string AgentNotFound { get; init; }
    public required string Back { get; init; }
    public required string SearchSessions { get; init; }
    public required string SearchPlaceholder { get; init; }
    public required string SearchAll { get; init; }
    public required string SearchLoading { get; init; }
    public required string SearchNoMatches { get; init; }
    public required string SearchMore { get; init; }
    public required string LanguageMenu { get; init; }
    public required string OpenDataFolder { get; init; }
    public required string Exit { get; init; }

    // Add-subscription dialog.
    public required string AddTitle { get; init; }
    public required string AddName { get; init; }
    public required string AddToken { get; init; }
    public required string AddGetToken { get; init; }
    public required string AddHelp { get; init; }
    public required string AddButton { get; init; }
    public required string RemoveTitle { get; init; }
    public required string RemoveText { get; init; }

    // Validation.
    public required string ErrNameRequired { get; init; }
    public required string ErrNameTooLong { get; init; }
    public required string ErrNameTaken { get; init; }
    public required string ErrTokenInvalid { get; init; }
    public required string ErrNotFound { get; init; }
    public required string ErrMainImmutable { get; init; }

    public string SessionCount(long n) => Language == Language.Ru
        ? $"{n} {Plural.Ru(n, "сессия", "сессии", "сессий")}"
        : $"{n} {(n == 1 ? "session" : "sessions")}";

    public string Tooltip(int sessions, int working)
    {
        if (sessions == 0)
        {
            return $"{AppTitle} · {NoSessionsShort}";
        }

        var head = $"{AppTitle} · {SessionCount(sessions)}";
        return working > 0 ? $"{head} · {working} {Working}" : head;
    }

    /// <summary>The card's title strip: "2 working · 1 idle", each part only when there are such sessions.</summary>
    public string SessionSummary(int working, int idle)
    {
        var parts = new List<string>(2);
        if (working > 0)
        {
            parts.Add($"{working} {(Language == Language.Ru ? Plural.Ru(working, "работает", "работают", "работают") : Working)}");
        }

        if (idle > 0)
        {
            parts.Add($"{idle} {(Language == Language.Ru ? Plural.Ru(idle, "ждёт", "ждут", "ждут") : Idle)}");
        }

        return string.Join(" · ", parts);
    }

    public string HotkeyActionName(Config.HotkeyAction action) => action switch
    {
        Config.HotkeyAction.ToggleCard => HotkeyToggleCard,
        Config.HotkeyAction.NewAgent => NewAgent,
        _ => HotkeyHistory,
    };

    public string ErrorText(AccountError error) => error switch
    {
        AccountError.NameRequired => ErrNameRequired,
        AccountError.NameTooLong => ErrNameTooLong,
        AccountError.NameTaken => ErrNameTaken,
        AccountError.TokenInvalid => ErrTokenInvalid,
        AccountError.NotFound => ErrNotFound,
        AccountError.MainImmutable => ErrMainImmutable,
        _ => ActionError,
    };

    public string AccountName(Account account) =>
        account.IsMain && account.Name == Account.DefaultMainName ? MainAccountName : account.Name;
}
