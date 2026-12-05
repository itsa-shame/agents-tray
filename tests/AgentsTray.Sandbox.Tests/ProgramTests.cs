namespace AgentsTray.Sandbox.Tests;

public class ProgramTests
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
    [InlineData("security", "security")]
    [InlineData("secret-tool", "secret-tool")]
    [InlineData("sandbox-emulator", null)]
    [InlineData("wtx", null)]
    public void A_file_name_picks_the_role_it_plays(string name, string? role)
    {
        Assert.Equal(role, Program.RoleOf(name));
    }

    [Theory]
    [InlineData("/home/user/.local/share/claude/versions/2.1.0", "claude")]
    [InlineData("/home/user/.local/bin/codex", "codex")]
    [InlineData("/home/user/.local/share/other/versions/2.1.0", null)]
    public void A_kept_claude_build_plays_claude_whatever_its_name(string path, string? role)
    {
        Assert.Equal(role, Program.RoleOfPath(path));
    }
}
