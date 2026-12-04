namespace AgentsTray.Emulators.Tests;

public class ProgramTests
{
    [Theory]
    [InlineData("claude", "claude")]
    [InlineData("claude-2.1.0-win32-x64", "claude")]
    [InlineData("codex", "codex")]
    [InlineData("agy", "agy")]
    [InlineData("antigravity", "agy")]
    [InlineData("cli_windows_x64", "agy")]
    [InlineData("wt", "wt")]
    [InlineData("agent-emulator", null)]
    [InlineData("wtx", null)]
    public void A_file_name_picks_the_role_it_plays(string name, string? role)
    {
        Assert.Equal(role, Program.RoleOf(name));
    }
}
