using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Clients.Net;
using AgentsToolkit.Sandbox.Storage.Claude;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Services.Claude;

/// <summary>
///     <c>claude auth login</c> (and <c>auth status</c>): a full sign-in into Claude Code's folder (CLAUDE_CONFIG_DIR, else
///     ~/.claude). The real one opens <c>claude.com/cai/oauth/authorize</c> in the browser and takes the code on its
///     callback. With no browser here, the callback counts as come: the code is exchanged with the hub's copy of
///     <c>platform.claude.com</c>, the credentials go to the folder's <c>.credentials.json</c> and the account to its
///     <c>.claude.json</c> (<c>oauthAccount</c>, with the plan the tray shows), the rest of that file kept. The token goes
///     nowhere else, never into the log.
/// </summary>
public sealed class ClaudeLogin(Cloud cloud, ClaudeHome home, ILogger<ClaudeLogin> logger)
{
    public const int Failed = 1;

    /// <summary>The plan an emulated sign-in has, as <c>oauthAccount.planDisplayName</c>.</summary>
    public const string Plan = "Max";

    private const string ClientId = "9d1c250a-e61b-44d9-88ed-5944d1962f5e";
    private const string RedirectUri = "https://platform.claude.com/oauth/code/callback";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    public async Task<int> LoginAsync()
    {
        logger.LogInformation("Opening browser to sign in…");
        logger.LogInformation("https://claude.com/cai/oauth/authorize?code=true&client_id={ClientId}", ClientId);
        using var response = await cloud.PostJsonAsync(cloud.Map("https://platform.claude.com/v1/oauth/token"),
            new JsonObject
            {
                ["grant_type"] = "authorization_code",
                ["code"] = "emulated-code",
                ["redirect_uri"] = RedirectUri,
                ["client_id"] = ClientId
            });
        var token = response is { IsSuccessStatusCode: true }
            ? JsonNode.Parse(await response.Content.ReadAsStringAsync())?["access_token"]?.GetValue<string>()
            : null;
        if (token is null)
        {
            logger.LogError("Login failed: the code could not be exchanged.");
            return Failed;
        }

        Directory.CreateDirectory(home.ConfigDir);
        await File.WriteAllTextAsync(home.CredentialsFile, new JsonObject
        {
            ["claudeAiOauth"] = new JsonObject
            {
                ["accessToken"] = token,
                ["subscriptionType"] = "max",
                ["rateLimitTier"] = "default_claude_max_5x"
            }
        }.ToJsonString(Indented));
        var config = ReadConfig() ?? new JsonObject();
        config["oauthAccount"] = new JsonObject
        {
            ["accountUuid"] = Guid.NewGuid().ToString(),
            ["emailAddress"] = "user@example.com",
            ["planDisplayName"] = Plan
        };
        await File.WriteAllTextAsync(home.GlobalConfigFile, config.ToJsonString(Indented));
        logger.LogInformation("Login successful.");
        return 0;
    }

    /// <summary>What <c>claude auth status</c> prints: JSON with whether the folder is signed in and where it is.</summary>
    public int Status()
    {
        var status = new JsonObject
        {
            ["loggedIn"] = ReadConfig()?["oauthAccount"] is not null,
            ["configDirectory"] = home.ConfigDir
        };
        logger.LogInformation("{Status}", status.ToJsonString(Indented));
        return 0;
    }

    private JsonObject? ReadConfig()
    {
        return File.Exists(home.GlobalConfigFile)
            ? JsonNode.Parse(File.ReadAllText(home.GlobalConfigFile)) as JsonObject
            : null;
    }
}
