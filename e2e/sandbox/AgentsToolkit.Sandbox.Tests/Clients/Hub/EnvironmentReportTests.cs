using AgentsToolkit.Sandbox.Clients.Hub;

namespace AgentsToolkit.Sandbox.Tests.Clients.Hub;

public class EnvironmentReportTests
{
    [Theory]
    [InlineData("CLAUDE_CODE_OAUTH_TOKEN", true)]
    [InlineData("OPENAI_API_KEY", true)]
    [InlineData("MY_SECRET", true)]
    [InlineData("DISABLE_TELEMETRY", false)]
    [InlineData("CODEX_HOME", false)]
    [InlineData("AGENTS_TOOLKIT_ACCOUNT", false)]
    public void Variables_named_like_secrets_are_reported_hidden(string name, bool secret)
    {
        Assert.Equal(secret, EnvironmentReport.IsSecret(name));
    }
}
