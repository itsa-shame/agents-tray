using AgentsTray.Core.Services.Launch.Commands;
using AgentsTray.Core.Services.Launch.Terminals;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;

namespace AgentsTray.Core.Tests.Services.Launch;

public class AgentLaunchTests
{
    private const string Cli = @"C:\Users\user\AppData\Local\Programs\AgentsTray\agents-tray-cli.exe";
    private const string ThreadId = "019a8f3c-1d2e-7a10-9b3c-0123456789ab";

    [Theory]
    [InlineData("claude", AgentKind.Claude)]
    [InlineData("Codex", AgentKind.Codex)]
    [InlineData(" antigravity ", AgentKind.Antigravity)]
    [InlineData("agy", AgentKind.Antigravity)]
    public void Agent_codes_parse_and_round_trip(string code, AgentKind expected)
    {
        Assert.Equal(expected, AgentKinds.Parse(code));
        Assert.Equal(expected, AgentKinds.Parse(AgentKinds.Code(expected)));
    }

    [Fact]
    public void Unknown_agent_codes_are_null_and_names_are_the_products()
    {
        Assert.Null(AgentKinds.Parse("gemini"));
        Assert.Null(AgentKinds.Parse(null));
        Assert.Equal(["Claude", "Codex", "Antigravity"], AgentKinds.All.Select(AgentKinds.DisplayName));
        Assert.Equal("codex", AgentKinds.LoginId(AgentKind.Codex));
    }

    [Fact]
    public void Codex_resumes_by_thread_id_and_antigravity_by_conversation()
    {
        var codex = AgentCommand.For(AgentKind.Codex, @"C:\Users\user\AppData\Roaming\npm\codex.cmd",
            @"D:\Projects\site", "main", null, ThreadId);
        var agy = AgentCommand.For(AgentKind.Antigravity, @"C:\Users\user\AppData\Local\agy\bin\agy.exe",
            @"D:\Projects\site", "main", null, ThreadId);
        var fresh = AgentCommand.For(AgentKind.Codex, "/usr/local/bin/codex", "/home/user/Projects/site", "main", null,
            null);

        Assert.Equal(["resume", ThreadId], codex.Arguments);
        Assert.Equal(@"D:\Projects\site", codex.WorkingDirectory);
        Assert.Empty(codex.Environment);
        Assert.Equal(["--conversation", ThreadId], agy.Arguments);
        Assert.Empty(fresh.Arguments);
    }

    [Fact]
    public void Claude_keeps_its_own_command_and_bad_ids_are_refused()
    {
        var claude = AgentCommand.For(AgentKind.Claude, @"C:\Users\user\.local\bin\claude.exe", @"D:\Projects", "main",
            null, ThreadId);

        Assert.Equal(["--resume", ThreadId], claude.Arguments);
        Assert.Equal("main", claude.Environment[ClaudeCommand.AccountVariable]);
        Assert.Throws<ArgumentException>(() =>
            AgentCommand.For(AgentKind.Codex, "codex", @"D:\Projects", "main", null, "x & calc"));
    }

    [Fact]
    public void Signing_in_runs_codex_login_and_plain_agy()
    {
        var codex = AgentCommand.For(AgentKind.Codex, "/usr/local/bin/codex", "/home/user", "codex", null, null, true);
        var agy = AgentCommand.For(AgentKind.Antigravity, "/usr/local/bin/agy", "/home/user", "antigravity", null, null,
            true);
        var terminals = new WindowsTerminalCommands();
        var spec = terminals.ForAgent(new LaunchRequest(@"C:\Users\user", "main", null, AgentKind.Codex, true), Cli,
            TerminalTarget.NewWindow);

        Assert.Equal(["login"], codex.Arguments);
        Assert.Empty(agy.Arguments);
        Assert.Equal(["-w", "new", "new-tab", "-d", @"C:\Users\user", Cli, "run", "--agent", "codex", "--sign-in"],
            spec.Arguments);
        Assert.Equal(["-w", "new", "new-tab", "-d", @"C:\Users\user", Cli, "run", "--account", "team", "--sign-in"],
            terminals.ForAgent(new LaunchRequest(@"C:\Users\user", "team", null, AgentKind.Claude, true), Cli,
                TerminalTarget.NewWindow).Arguments);
        Assert.Throws<ArgumentException>(() =>
            terminals.ForAgent(new LaunchRequest(@"C:\Users\user", "main", ThreadId, AgentKind.Codex, true), Cli,
                TerminalTarget.NewWindow));
    }

    [Fact]
    public void A_claude_folder_runs_with_its_config_dir_and_signs_in_with_auth_login()
    {
        var folder = OperatingSystem.IsWindows()
            ? @"C:\Users\user\AppData\Local\AgentsTray\claude\team"
            : "/home/user/.local/share/AgentsTray/claude/team";

        var run = AgentCommand.For(AgentKind.Claude, "/usr/local/bin/claude", "/home/user/src", "team", null, null,
            accountFolder: folder);
        var signIn = AgentCommand.For(AgentKind.Claude, "/usr/local/bin/claude", "/home/user", "team", null, null, true,
            folder);
        var token = AgentCommand.For(AgentKind.Claude, "/usr/local/bin/claude", "/home/user", "work", "sk-ant-oat01-x",
            null);

        Assert.Empty(run.Arguments);
        Assert.Equal(folder, run.Environment["CLAUDE_CONFIG_DIR"]);
        Assert.Null(run.Environment["CLAUDE_CODE_OAUTH_TOKEN"]);
        Assert.Equal("team", run.Environment["AGENTS_TRAY_ACCOUNT"]);
        Assert.Equal(["auth", "login"], signIn.Arguments);
        Assert.Equal(folder, signIn.Environment["CLAUDE_CONFIG_DIR"]);
        Assert.False(token.Environment.ContainsKey("CLAUDE_CONFIG_DIR"));
        Assert.Equal("sk-ant-oat01-x", token.Environment["CLAUDE_CODE_OAUTH_TOKEN"]);
        Assert.Throws<ArgumentException>(() =>
            AgentCommand.For(AgentKind.Claude, "/usr/local/bin/claude", "/home/user", "work", "sk-ant-oat01-x", null,
                true));
        Assert.Throws<ArgumentException>(() =>
            AgentCommand.For(AgentKind.Claude, "/usr/local/bin/claude", "/home/user", "team", null, null));
    }

    [Fact]
    public void Terminals_pass_a_codex_or_antigravity_subscription_unless_it_is_the_main_one()
    {
        var terminals = new WindowsTerminalCommands();

        var work = terminals.ForAgent(new LaunchRequest(@"D:\Projects", "work", ThreadId, AgentKind.Codex), Cli,
            TerminalTarget.NewWindow);
        var main = terminals.ForAgent(new LaunchRequest(@"D:\Projects", "codex", null, AgentKind.Codex), Cli,
            TerminalTarget.NewWindow);
        var signIn = terminals.ForAgent(new LaunchRequest(@"D:\Projects", "work", null, AgentKind.Codex, true), Cli,
            TerminalTarget.NewWindow);
        var agy = terminals.ForAgent(new LaunchRequest(@"D:\Projects", "second", null, AgentKind.Antigravity), Cli,
            TerminalTarget.NewWindow);
        var agyMain = terminals.ForAgent(new LaunchRequest(@"D:\Projects", "antigravity", null, AgentKind.Antigravity),
            Cli, TerminalTarget.NewWindow);

        Assert.Equal(
        [
            "-w", "new", "new-tab", "-d", @"D:\Projects", Cli, "run", "--agent", "codex", "--account", "work",
            "--resume", ThreadId
        ], work.Arguments);
        Assert.Equal(["-w", "new", "new-tab", "-d", @"D:\Projects", Cli, "run", "--agent", "codex"], main.Arguments);
        Assert.Equal(["run", "--agent", "codex", "--account", "work", "--sign-in"], signIn.Arguments.Skip(6));
        Assert.Equal(["run", "--agent", "antigravity", "--account", "second"], agy.Arguments.Skip(6));
        Assert.Equal(["run", "--agent", "antigravity"], agyMain.Arguments.Skip(6));
    }

    [Fact]
    public void An_antigravity_subscription_runs_agy_on_its_folder_with_the_token_in_a_file()
    {
        var home = Path.Combine(Path.GetTempPath(), "AgentsTray", "agy", "second");

        var second = AgentCommand.For(AgentKind.Antigravity, "agy", "/home/user/site", "second", null, ThreadId,
            accountFolder: home);
        var signIn = AgentCommand.For(AgentKind.Antigravity, "agy", "/home/user/site", "second", null, null, true,
            home);
        var main = AgentCommand.For(AgentKind.Antigravity, "agy", "/home/user/site", "antigravity", null, null);

        Assert.Equal([$"--gemini_dir={home}", "--conversation", ThreadId], second.Arguments);
        Assert.Equal(new Dictionary<string, string?> { ["SSH_CONNECTION"] = "127.0.0.1 0 127.0.0.1 22" },
            second.Environment);
        Assert.Equal([$"--gemini_dir={home}"], signIn.Arguments);
        Assert.Empty(main.Arguments);
        Assert.Empty(main.Environment);
    }

    [Fact]
    public void A_codex_subscription_runs_with_its_folder_as_codex_home()
    {
        var home = Path.Combine(Path.GetTempPath(), "AgentsTray", "codex", "work");
        var work = AgentCommand.For(AgentKind.Codex, "/usr/local/bin/codex", "/home/user/site", "work", null, null,
            accountFolder: home);
        var main = AgentCommand.For(AgentKind.Codex, "/usr/local/bin/codex", "/home/user/site", "codex", null, null);

        Assert.Equal(new Dictionary<string, string?> { ["CODEX_HOME"] = home }, work.Environment);
        Assert.Empty(main.Environment);
        Assert.Throws<ArgumentException>(() =>
            AgentCommand.For(AgentKind.Codex, "codex", "/home/user", "work", null, null, accountFolder: "relative"));
    }

    [Fact]
    public void Session_markers_of_every_agent_are_dropped_but_user_settings_stay()
    {
        string[] names =
        [
            "CODEX_THREAD_ID", "CODEX_SANDBOX", "CODEX_MANAGED_BY_NPM", "CODEX_HOME", "ANTIGRAVITY_CSRF_TOKEN",
            "ANTIGRAVITY_DISABLE_EMBEDDED_RIPGREP", "PLUGIN_ROOT", "GEMINI_API_KEY"
        ];

        var dropped = ClaudeCommand.InheritedSessionVariables(names, name => name == "PLUGIN_ROOT");

        Assert.Equal(["CODEX_THREAD_ID", "CODEX_SANDBOX", "CODEX_MANAGED_BY_NPM", "ANTIGRAVITY_CSRF_TOKEN"], dropped);
    }
}