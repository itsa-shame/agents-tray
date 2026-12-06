using System.Text.Json.Nodes;
using AgentsTray.Sandbox.Clients.Net;
using AgentsTray.Sandbox.Logging;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Sandbox.Services.Claude;

/// <summary>
///     <c>claude setup-token</c>: a long-lived token for a subscription. The real one opens Claude's authorize page
///     (<c>claude.ai/oauth/authorize</c>), waits for the code the page shows to be pasted, exchanges it at
///     <c>platform.claude.com/v1/oauth/token</c> and prints the token. The page is only printed here; a code pasted on
///     the input is exchanged with the hub's copy of <c>platform.claude.com</c>, and closed input ends it, as Ctrl+D does.
///     The token goes to the terminal only, never into the log file.
/// </summary>
public sealed class ClaudeSetupToken(Cloud cloud, TextReader input, ILogger<ClaudeSetupToken> logger)
{
    public const string ClientId = "9d1c250a-e61b-44d9-88ed-5944d1962f5e";
    public const int Cancelled = 1;
    private const string RedirectUri = "https://platform.claude.com/oauth/code/callback";

    public async Task<int> RunAsync()
    {
        logger.LogInformation(
            "This will guide you through long-lived (1-year) authentication token setup for your Claude account.");
        logger.LogInformation("");
        logger.LogInformation("Browser didn't open? Use the url below to sign in:");
        logger.LogInformation("");
        logger.LogInformation("https://claude.ai/oauth/authorize?code=true&client_id={ClientId}&response_type=code" +
                              "&redirect_uri={RedirectUri}&scope=user%3Ainference", ClientId,
            Uri.EscapeDataString(RedirectUri));
        logger.LogInformation("");
        logger.LogPrompt("Paste code here if prompted > ");
        var code = (await input.ReadLineAsync())?.Trim();
        if (string.IsNullOrEmpty(code))
        {
            logger.LogInformation("");
            logger.LogError("Cancelled.");
            return Cancelled;
        }

        var token = await ExchangeAsync(code);
        if (token is null)
        {
            logger.LogError("OAuth error: the code could not be exchanged.");
            return Cancelled;
        }

        logger.LogInformation("✓ Long-lived authentication token created successfully!");
        logger.LogInformation("");
        logger.LogInformation("Your OAuth token (valid for 1 year):");
        logger.LogInformation("");
        logger.LogSecret(token);
        logger.LogInformation("");
        logger.LogInformation("Store this token securely. You won't be able to see it again.");
        return 0;
    }

    /// <summary>The access token the token endpoint gives for <paramref name="code" />; null when it gives none.</summary>
    private async Task<string?> ExchangeAsync(string code)
    {
        using var response = await cloud.PostJsonAsync(cloud.Map("https://platform.claude.com/v1/oauth/token"),
            new JsonObject
            {
                ["grant_type"] = "authorization_code",
                ["code"] = code,
                ["redirect_uri"] = RedirectUri,
                ["client_id"] = ClientId
            });
        return response is { IsSuccessStatusCode: true }
            ? JsonNode.Parse(await response.Content.ReadAsStringAsync())?["access_token"]?.GetValue<string>()
            : null;
    }
}
