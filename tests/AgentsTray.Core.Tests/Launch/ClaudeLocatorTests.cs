using AgentsTray.Core.Launch;
using AgentsTray.Core.Platform;

namespace AgentsTray.Core.Tests.Launch;

public class ClaudeLocatorTests
{
    [Fact]
    public void Prefers_the_native_installer_location()
    {
        using var home = new TempDir();
        using var other = new TempDir();
        var native = home.Write(Path.Combine(".local", "bin", "claude.exe"), "");
        other.Write("claude.exe", "");

        Assert.Equal(native, ClaudeLocator.Find(HostOs.Windows, home.Path, other.Path));
    }

    [Fact]
    public void Falls_back_to_path_entries_and_skips_junk()
    {
        if (!OperatingSystem.IsWindows())
        {
            return; // The PATH below uses Windows separators.
        }

        using var home = new TempDir();
        using var bin = new TempDir();
        var onPath = bin.Write("claude.exe", "");

        Assert.Equal(onPath, ClaudeLocator.Find(HostOs.Windows, home.Path, $"  ;\"{bin.Path}\";relative;"));
    }

    [Fact]
    public void On_macos_and_linux_the_name_has_no_extension_and_the_old_local_install_counts()
    {
        using var home = new TempDir();
        var local = home.Write(Path.Combine(".claude", "local", "claude"), "");

        Assert.Equal("claude", ClaudeLocator.ExecutableName(HostOs.MacOS));
        Assert.Equal(local, ClaudeLocator.Find(HostOs.MacOS, home.Path, null));
        Assert.Equal(local, ClaudeLocator.Find(HostOs.Linux, home.Path, ""));
    }

    [Fact]
    public void Nothing_found_is_null()
    {
        using var home = new TempDir();
        Assert.Null(ClaudeLocator.Find(HostOs.Windows, home.Path, null));
    }
}
