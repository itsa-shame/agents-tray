using System.Text;
using AgentsTray.Sandbox.Agents.Agy;
using AgentsTray.Sandbox.Agents.Claude;
using AgentsTray.Sandbox.Agents.Codex;
using AgentsTray.Sandbox.Hub;
using AgentsTray.Sandbox.Net;

namespace AgentsTray.Sandbox.Tests.Agents;

[Collection(ConsoleCollection.Name)]
public class SignInTests
{
    [Fact]
    public void Codex_reads_the_account_id_from_the_id_token_s_claims()
    {
        var payload = Convert.ToBase64String(Encoding.UTF8.GetBytes(
                """{"email":"user@example.com","https://api.openai.com/auth":{"chatgpt_account_id":"11111111-2222-4333-8444-555555555555"}}"""))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

        Assert.Equal("11111111-2222-4333-8444-555555555555", CodexLogin.AccountId($"e30.{payload}.signature"));
        Assert.Null(CodexLogin.AccountId("not-a-jwt"));
        Assert.Null(CodexLogin.AccountId("e30.e30.signature"));
    }

    [Fact]
    public async Task Setup_token_with_nothing_pasted_is_cancelled_and_sends_nothing()
    {
        using var cloud = new Cloud(null);
        var output = Console.Out;
        Console.SetOut(TextWriter.Null);
        try
        {
            Assert.Equal(ClaudeSetupToken.Cancelled, await new ClaudeSetupToken(cloud, new StringReader("")).RunAsync());
        }
        finally
        {
            Console.SetOut(output);
        }
    }

    [Fact]
    public async Task Agy_with_a_login_in_its_folder_starts_without_signing_in()
    {
        var folder = Directory.CreateTempSubdirectory("agy-sign-in-").FullName;
        try
        {
            var home = new AgyHome(folder);
            Directory.CreateDirectory(home.CliDir);
            await File.WriteAllTextAsync(home.TokenFile, """{"access_token":"emulated"}""");
            using var cloud = new Cloud(null);

            Assert.True(await new AgySignIn(cloud, home).EnsureAsync());
            Assert.Equal("""{"access_token":"emulated"}""", await File.ReadAllTextAsync(home.TokenFile));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Theory]
    [InlineData("CLAUDE_CODE_OAUTH_TOKEN", true)]
    [InlineData("OPENAI_API_KEY", true)]
    [InlineData("MY_SECRET", true)]
    [InlineData("DISABLE_TELEMETRY", false)]
    [InlineData("CODEX_HOME", false)]
    [InlineData("AGENTS_TRAY_ACCOUNT", false)]
    public void Variables_named_like_secrets_are_reported_hidden(string name, bool secret)
    {
        Assert.Equal(secret, EnvironmentReport.IsSecret(name));
    }
}
