using System.Text;
using AgentsToolkit.Sandbox.Clients.Net;
using AgentsToolkit.Sandbox.Services.Codex;
using AgentsToolkit.Sandbox.Storage.Codex;

namespace AgentsToolkit.Sandbox.Tests.Services.Codex;

public sealed class CodexLoginTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("at-codex-login-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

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
    public async Task Without_a_token_endpoint_the_login_fails_on_stderr_and_writes_no_auth_file()
    {
        using var terminal = new TerminalCapture();
        using var cloud = new Cloud(null);
        var home = new CodexHome(_folder.FullName);

        var exitCode = await new CodexLogin(cloud, home, terminal.Logger<CodexLogin>()).RunAsync();

        Assert.Equal(CodexLogin.Failed, exitCode);
        Assert.StartsWith("Starting local login server on http://localhost:1455.\n", terminal.Output);
        Assert.Contains("redirect_uri=http%3A%2F%2Flocalhost%3A1455%2Fauth%2Fcallback&scope=", terminal.Output);
        Assert.Equal("Login failed: the token exchange did not succeed.\n", terminal.Errors);
        Assert.False(File.Exists(home.AuthFile));
    }
}
