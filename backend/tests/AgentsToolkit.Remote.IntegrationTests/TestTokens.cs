using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Config.Tokens;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>The token of an agent on this computer, made and copied as the user does on the MCP server page.</summary>
internal static class TestTokens
{
    private const string Id = "00000000000000000000000000000001";

    /// <summary>The only token there is, with these rights; its text.</summary>
    public static async Task<string> GiveAsync(TestBackend backend, AgentSessions allowed)
    {
        await backend.Client.Settings.ApplyAsync(new SettingsDraft
        {
            AgentTokens = new AgentTokens([new AgentToken(Id, "Test", allowed, [])])
        });
        return (await backend.Client.Settings.AgentTokenAsync(Id)).Token;
    }

    public static Task DeleteAsync(TestBackend backend)
    {
        return backend.Client.Settings.ApplyAsync(new SettingsDraft { AgentTokens = AgentTokens.None });
    }
}
