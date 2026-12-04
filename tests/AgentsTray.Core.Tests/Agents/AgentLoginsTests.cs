using AgentsTray.Core.Agents;
using AgentsTray.Core.Paths;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Tests.Agents;

public class AgentLoginsTests
{
    [Fact]
    public void Claude_always_counts_as_signed_in()
    {
        using var dir = new TempDir();

        Assert.True(AgentLogins.IsSignedIn(AgentKind.Claude, new CodexPaths(dir.Combine("codex")),
            AntigravityPaths.For(dir.Path)));
    }

    [Fact]
    public void Codex_is_signed_in_once_its_auth_file_exists()
    {
        using var dir = new TempDir();
        var codex = new CodexPaths(dir.Combine("codex"));
        var agy = AntigravityPaths.For(dir.Path);
        dir.Write(Path.Combine("codex", "sessions", "x.txt"), "");

        var before = AgentLogins.IsSignedIn(AgentKind.Codex, codex, agy);
        dir.Write(Path.Combine("codex", "auth.json"), "{}");

        Assert.False(before);
        Assert.True(AgentLogins.IsSignedIn(AgentKind.Codex, codex, agy));
    }

    [Theory]
    [InlineData("history.jsonl")]
    [InlineData("conversation_summaries.db")]
    [InlineData("antigravity-oauth-token")]
    [InlineData("conversations/abc.pb")]
    public void Antigravity_is_signed_in_once_its_cli_has_worked_here(string file)
    {
        using var dir = new TempDir();
        var codex = new CodexPaths(dir.Combine("codex"));
        var agy = AntigravityPaths.For(dir.Path);
        dir.Write(Path.Combine(".gemini", "antigravity-cli", "settings.json"), "{}");

        var before = AgentLogins.IsSignedIn(AgentKind.Antigravity, codex, agy);
        dir.Write(Path.Combine(".gemini", "antigravity-cli", file), "x");

        Assert.False(before);
        Assert.True(AgentLogins.IsSignedIn(AgentKind.Antigravity, codex, agy));
    }
}