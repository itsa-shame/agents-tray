using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Agents.Models;

namespace AgentsToolkit.Core.Tests.Services.Agents;

public class ClaudeAgentTests
{
    private static ClaudeAgent Agent(HostOs os, string home, string? pathVariable)
    {
        return new ClaudeAgent(new ClaudePaths(Path.Combine(home, ".claude")),
            new AgentMachine(os, new LocatorFolders(home, null, null), pathVariable));
    }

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
    public void Prefers_the_native_installer_location()
    {
        using var home = new TempDir();
        using var other = new TempDir();
        var native = home.Write(Path.Combine(".local", "bin", "claude.exe"), "");
        other.Write("claude.exe", "");

        Assert.Equal(native, Agent(HostOs.Windows, home.Path, other.Path).FindExecutable());
    }

    [Fact]
    public void Falls_back_to_path_entries_and_skips_junk()
    {
        if (!OperatingSystem.IsWindows()) return; // The PATH below uses Windows separators.

        using var home = new TempDir();
        using var bin = new TempDir();
        var onPath = bin.Write("claude.exe", "");

        Assert.Equal(onPath, Agent(HostOs.Windows, home.Path, $"  ;\"{bin.Path}\";relative;").FindExecutable());
    }

    [Fact]
    public void On_macos_and_linux_the_name_has_no_extension_and_the_old_local_install_counts()
    {
        using var home = new TempDir();
        var local = home.Write(Path.Combine(".claude", "local", "claude"), "");

        Assert.Equal("claude", Agent(HostOs.MacOS, home.Path, null).CommandName);
        Assert.Equal(local, Agent(HostOs.MacOS, home.Path, null).FindExecutable());
        Assert.Equal(local, Agent(HostOs.Linux, home.Path, "").FindExecutable());
    }

    [Fact]
    public void An_npm_shim_is_not_taken_for_claude()
    {
        using var home = new TempDir();
        using var bin = new TempDir();
        bin.Write("claude.cmd", "");

        Assert.Null(Agent(HostOs.Windows, home.Path, bin.Path).FindExecutable());
    }

    [Fact]
    public void Nothing_found_is_null()
    {
        using var home = new TempDir();
        Assert.Null(Agent(HostOs.Windows, home.Path, null).FindExecutable());
    }

    [Fact]
    public void Claude_always_counts_as_signed_in()
    {
        using var home = new TempDir();

        Assert.True(Agent(HostOs.Linux, home.Path, null).IsSignedIn());
    }
}