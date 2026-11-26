using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Platform;

namespace AgentsTray.Core.Tests.Launch;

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
        var codex = AgentCommand.For(AgentKind.Codex, @"C:\Users\user\AppData\Roaming\npm\codex.cmd", @"D:\Projects\site", "main", null, ThreadId);
        var agy = AgentCommand.For(AgentKind.Antigravity, @"C:\Users\user\AppData\Local\agy\bin\agy.exe", @"D:\Projects\site", "main", null, ThreadId);
        var fresh = AgentCommand.For(AgentKind.Codex, "/usr/local/bin/codex", "/home/user/Projects/site", "main", null, null);

        Assert.Equal(["resume", ThreadId], codex.Arguments);
        Assert.Equal(@"D:\Projects\site", codex.WorkingDirectory);
        Assert.Empty(codex.Environment);
        Assert.Equal(["--conversation", ThreadId], agy.Arguments);
        Assert.Empty(fresh.Arguments);
    }

    [Fact]
    public void Claude_keeps_its_own_command_and_bad_ids_are_refused()
    {
        var claude = AgentCommand.For(AgentKind.Claude, @"C:\Users\user\.local\bin\claude.exe", @"D:\Projects", "main", null, ThreadId);

        Assert.Equal(["--resume", ThreadId], claude.Arguments);
        Assert.Equal("main", claude.Environment[ClaudeCommand.AccountVariable]);
        Assert.Throws<ArgumentException>(() => AgentCommand.For(AgentKind.Codex, "codex", @"D:\Projects", "main", null, "x & calc"));
    }

    [Fact]
    public void Signing_in_runs_codex_login_and_plain_agy()
    {
        var codex = AgentCommand.For(AgentKind.Codex, "/usr/local/bin/codex", "/home/user", "codex", null, null, signIn: true);
        var agy = AgentCommand.For(AgentKind.Antigravity, "/usr/local/bin/agy", "/home/user", "antigravity", null, null, signIn: true);
        var terminals = new WindowsTerminalCommands();
        var spec = terminals.ForAgent(new LaunchRequest(@"C:\Users\user", "main", null, AgentKind.Codex, SignIn: true), Cli, TerminalTarget.NewWindow);

        Assert.Equal(["login"], codex.Arguments);
        Assert.Empty(agy.Arguments);
        Assert.Equal(["-w", "new", "new-tab", "-d", @"C:\Users\user", Cli, "run", "--agent", "codex", "--sign-in"], spec.Arguments);
        Assert.Throws<ArgumentException>(() =>
            terminals.ForAgent(new LaunchRequest(@"C:\Users\user", "main", null, AgentKind.Claude, SignIn: true), Cli, TerminalTarget.NewWindow));
        Assert.Throws<ArgumentException>(() =>
            terminals.ForAgent(new LaunchRequest(@"C:\Users\user", "main", ThreadId, AgentKind.Codex, SignIn: true), Cli, TerminalTarget.NewWindow));
    }

    [Fact]
    public void Terminals_pass_the_agent_instead_of_a_subscription()
    {
        var spec = new WindowsTerminalCommands().ForAgent(
            new LaunchRequest(@"D:\Projects", "work", ThreadId, AgentKind.Codex), Cli, TerminalTarget.NewWindow);

        Assert.Equal(["-w", "new", "new-tab", "-d", @"D:\Projects", Cli, "run", "--agent", "codex", "--resume", ThreadId], spec.Arguments);
    }

    [Fact]
    public void Session_markers_of_every_agent_are_dropped_but_user_settings_stay()
    {
        string[] names =
        [
            "CODEX_THREAD_ID", "CODEX_SANDBOX", "CODEX_MANAGED_BY_NPM", "CODEX_HOME", "ANTIGRAVITY_CSRF_TOKEN",
            "ANTIGRAVITY_DISABLE_EMBEDDED_RIPGREP", "PLUGIN_ROOT", "GEMINI_API_KEY",
        ];

        var dropped = ClaudeCommand.InheritedSessionVariables(names, name => name == "PLUGIN_ROOT");

        Assert.Equal(["CODEX_THREAD_ID", "CODEX_SANDBOX", "CODEX_MANAGED_BY_NPM", "ANTIGRAVITY_CSRF_TOKEN"], dropped);
    }

    [Fact]
    public void Windows_prefers_the_standalone_codex_then_a_native_exe_on_path_over_an_npm_shim()
    {
        using var root = new TempDir();
        var local = root.Combine("Local");
        var roaming = root.Combine("Roaming");
        var bin = root.Combine("bin");
        var shim = root.Write(Path.Combine("Roaming", "npm", "codex.cmd"), "");
        var folders = new LocatorFolders(root.Path, local, roaming);

        Assert.Equal(shim, AgentLocator.Find(AgentKind.Codex, HostOs.Windows, folders, null));

        var onPath = root.Write(Path.Combine("bin", "codex.exe"), "");
        root.Write(Path.Combine("bin", "codex.cmd"), "");
        Assert.Equal(onPath, AgentLocator.Find(AgentKind.Codex, HostOs.Windows, folders, bin));

        var standalone = root.Write(Path.Combine("Local", "Programs", "OpenAI", "Codex", "bin", "codex.exe"), "");
        Assert.Equal(standalone, AgentLocator.Find(AgentKind.Codex, HostOs.Windows, folders, bin));
    }

    [Fact]
    public void Antigravity_is_found_where_its_installer_puts_it()
    {
        using var root = new TempDir();
        var folders = new LocatorFolders(root.Path, root.Combine("Local"), root.Combine("Roaming"));
        Assert.Null(AgentLocator.Find(AgentKind.Antigravity, HostOs.Windows, folders, null));

        var winget = root.Write(Path.Combine("Local", "Microsoft", "WinGet", "Links", "agy.exe"), "");
        Assert.Equal(winget, AgentLocator.Find(AgentKind.Antigravity, HostOs.Windows, folders, null));

        var installer = root.Write(Path.Combine("Local", "agy", "bin", "agy.exe"), "");
        Assert.Equal(installer, AgentLocator.Find(AgentKind.Antigravity, HostOs.Windows, folders, null));

        var unix = root.Write(Path.Combine(".local", "bin", "agy"), "");
        Assert.Equal(unix, AgentLocator.Find(AgentKind.Antigravity, HostOs.Linux, folders, null));
        Assert.Equal("agy", AgentLocator.CommandName(AgentKind.Antigravity));
    }
}
