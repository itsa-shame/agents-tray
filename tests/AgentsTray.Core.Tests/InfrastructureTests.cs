using AgentsTray.Core.Accounts;
using AgentsTray.Core.Config;
using AgentsTray.Core.Logging;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Sessions;
using AgentsTray.Core.Text;

namespace AgentsTray.Core.Tests;

public class InfrastructureTests
{
    [Trait("Paths", "Windows")]
    [Fact]
    public void Claude_paths_follow_claude_config_dir_when_it_is_absolute()
    {
        Assert.Equal(@"E:\cfg", ClaudePaths.Resolve(@"E:\cfg", @"C:\Users\user").ConfigDir);
        Assert.Equal(@"C:\Users\user\.claude", ClaudePaths.Resolve("relative", @"C:\Users\user").ConfigDir);
        Assert.Equal(@"C:\Users\user\.claude", ClaudePaths.Resolve(null, @"C:\Users\user").ConfigDir);

        var paths = new ClaudePaths(@"C:\c");
        Assert.Equal(@"C:\c\sessions", paths.SessionsDir);
        Assert.Equal(@"C:\c\history.jsonl", paths.HistoryFile);
        Assert.Equal(@"C:\c\.credentials.json", paths.CredentialsFile);
        Assert.Equal(@"C:\c\settings.json", paths.SettingsFile);
        Assert.Equal(@"C:\c\projects\D--Projects-site", paths.ProjectDirFor(@"D:\Projects\site"));
        Assert.EndsWith(".claude", ClaudePaths.Default().ConfigDir, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void App_paths_live_in_local_app_data()
    {
        var paths = AppPaths.Default();

        Assert.EndsWith(AppPaths.FolderName, paths.DataDir, StringComparison.Ordinal);
        Assert.Equal(Path.Combine(paths.DataDir, "status"), paths.StatusDir);
        Assert.Equal(Path.Combine(paths.DataDir, "launches"), paths.LaunchDir);
        Assert.Equal(Path.Combine(paths.DataDir, "config.json"), paths.ConfigFile);
        Assert.Equal(Path.Combine(paths.DataDir, "accounts.json"), paths.AccountsFile);
        Assert.Equal(Path.Combine(paths.DataDir, "logs"), paths.LogDir);
    }

    [Fact]
    public void Config_defaults_start_agents_in_the_profile_folder()
    {
        var defaults = AppConfig.Defaults(@"C:\Users\user");

        Assert.Equal(@"C:\Users\user", defaults.DefaultFolder);
        Assert.Null(defaults.PinnedFolder);
        Assert.Null(defaults.LastFolder);
        Assert.Equal(Language.En, defaults.Language);
        Assert.Equal(TerminalTarget.NewWindow, defaults.Terminal);
    }

    [Fact]
    public void Agents_start_in_the_pinned_folder_else_the_last_one_else_home()
    {
        var defaults = AppConfig.Defaults(@"C:\Users\user");
        var used = defaults with { LastFolder = @"D:\Projects\site" };
        var pinned = used with { PinnedFolder = @"D:\Projects\shop" };

        Assert.Equal(@"D:\Projects\site", used.DefaultFolder);
        Assert.Equal(@"D:\Projects\shop", pinned.DefaultFolder);
        Assert.Equal(@"D:\Projects\site", (pinned with { PinnedFolder = null }).DefaultFolder);
    }

    [Fact]
    public void The_log_appends_and_rotates()
    {
        using var dir = new TempDir();
        var log = new FileLog(dir.Combine(@"logs\app.log"), maxBytes: 200);

        log.Info("started");
        log.Error("failed", new InvalidOperationException("boom"));
        Assert.Contains("ERROR failed | InvalidOperationException: boom", File.ReadAllText(log.Path));

        for (var i = 0; i < 10; i++)
        {
            log.Info("line " + new string('x', 40));
        }

        Assert.True(File.Exists(log.Path + ".1"));
        Assert.Contains("line", File.ReadAllText(log.Path));
    }

    [Fact]
    public void Plan_label_reads_a_credentials_file()
    {
        using var dir = new TempDir();
        var path = dir.Write(".credentials.json", """{"claudeAiOauth":{"subscriptionType":"max","rateLimitTier":"default_claude_max_5x"}}""");

        Assert.Equal("Max 5x", PlanLabel.FromCredentialsFile(path));
        Assert.Null(PlanLabel.FromCredentialsFile(dir.Combine("missing.json")));
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Recent_sessions_name_their_folder()
    {
        var recent = new RecentSession("abc", "Title", @"D:\Projects\site\", DateTimeOffset.UnixEpoch);
        Assert.Equal("site", recent.FolderName);
        Assert.Equal(@"C:\", ActiveSession.FolderNameOf(@"C:\"));
    }

    [Fact]
    public void Account_error_texts_exist_for_every_error()
    {
        var texts = Texts.For(Language.Ru);
        foreach (var error in Enum.GetValues<AccountError>())
        {
            Assert.False(string.IsNullOrWhiteSpace(texts.ErrorText(error)));
        }

        Assert.Equal("Основная", texts.AccountName(Account.Main(DateTimeOffset.UnixEpoch)));
        Assert.Equal("Work", texts.AccountName(new Account("work", "Work", false, "c", DateTimeOffset.UnixEpoch)));
    }
}
