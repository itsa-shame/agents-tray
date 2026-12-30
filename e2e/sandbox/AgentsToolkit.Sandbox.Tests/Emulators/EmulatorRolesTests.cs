using AgentsToolkit.Sandbox.Emulators;

namespace AgentsToolkit.Sandbox.Tests.Emulators;

public class EmulatorRolesTests
{
    [Theory]
    [InlineData("claude", "claude")]
    [InlineData("claude-2.1.0-win32-x64", "claude")]
    [InlineData("codex", "codex")]
    [InlineData("agy", "agy")]
    [InlineData("antigravity", "agy")]
    [InlineData("cli_windows_x64", "agy")]
    [InlineData("codex-x86_64-pc-windows-msvc", "codex")]
    [InlineData("wt", "wt")]
    [InlineData("winget", "winget")]
    [InlineData("xdg-terminal-exec", "xdg-terminal-exec")]
    [InlineData("osascript", "osascript")]
    [InlineData("security", null)]
    [InlineData("ssh", "ssh")]
    [InlineData("ssh-keygen", "ssh-keygen")]
    [InlineData("tmux", "tmux")]
    [InlineData("mutagen", "mutagen")]
    [InlineData("ai-memory", "ai-memory")]
    [InlineData("ai-memoryx", null)]
    [InlineData("chrome", "chrome")]
    [InlineData("scp", null)]
    [InlineData("sandbox-emulator", null)]
    [InlineData("wtx", null)]
    public void A_file_name_picks_the_role_it_plays(string name, string? role)
    {
        Assert.Equal(role, EmulatorRoles.Of(name)?.Name);
    }

    [Theory]
    [InlineData("/home/user/.local/share/claude/versions/2.1.0", "claude")]
    [InlineData("/home/user/.local/bin/codex", "codex")]
    [InlineData("/home/user/.local/share/other/versions/2.1.0", null)]
    public void A_kept_claude_build_plays_claude_whatever_its_name(string path, string? role)
    {
        Assert.Equal(role, EmulatorRoles.OfPath(path)?.Name);
    }

    [Fact]
    public void Every_role_has_its_own_name_and_the_message_names_them_all()
    {
        Assert.Equal(EmulatorRoles.All.Count, EmulatorRoles.All.Select(role => role.Name).Distinct().Count());
        Assert.Equal("claude, codex, agy, wt, xdg-terminal-exec, osascript, winget, ssh, ssh-keygen, tmux, mutagen, ai-memory or chrome",
            EmulatorRoles.Names);
    }
}
