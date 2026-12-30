using AgentsToolkit.Core.Services.ServerSessions.Tmux;

namespace AgentsToolkit.Core.Tests.Services.ServerSessions;

public sealed class TmuxConfigurationTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "at-tmux-conf-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }

    [Fact]
    public void The_configuration_names_its_version_and_keeps_every_key_for_the_agent()
    {
        var text = TmuxConfiguration.Text;

        Assert.True(TmuxConfiguration.Version >= 1);
        Assert.DoesNotContain('\r', text);
        Assert.Contains("set -g prefix None", text, StringComparison.Ordinal);
        Assert.Contains("set -g status off", text, StringComparison.Ordinal);
        Assert.Contains("set -g destroy-unattached off", text, StringComparison.Ordinal);
        Assert.Contains("set -g remain-on-exit off", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Options_newer_than_tmux_3_2a_are_set_quietly_so_an_older_tmux_shows_no_error()
    {
        string[] newer = ["allow-passthrough", "terminal-features", "extended-keys"];

        foreach (var line in TmuxConfiguration.Text.Split('\n').Where(line => newer.Any(line.Contains)))
            Assert.Matches(@"^set(-option)? -\w*q", line);
    }

    [Fact]
    public void The_file_is_written_once_and_again_only_when_its_text_changed()
    {
        var tmux = new TrayTmux(Path.Combine(_root, "data", "tmux"));

        Assert.True(TmuxConfiguration.Ensure(tmux));
        Assert.False(TmuxConfiguration.Ensure(tmux));
        Assert.Equal(TmuxConfiguration.Text, File.ReadAllText(tmux.ConfigFile));

        File.WriteAllText(tmux.ConfigFile, "# an older version\n");
        Assert.True(TmuxConfiguration.Ensure(tmux));
        Assert.Equal(TmuxConfiguration.Text, File.ReadAllText(tmux.ConfigFile));
        if (OperatingSystem.IsWindows()) return;

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(tmux.ConfigFile));
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
            File.GetUnixFileMode(tmux.Folder));
    }
}
