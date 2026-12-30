using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Clients.Net;
using AgentsToolkit.Sandbox.Storage.Agy;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Services.Agy;

/// <summary>
///     The Antigravity CLI's sign-in on start, when it finds no login: it opens Google's consent page
///     (<c>accounts.google.com/o/oauth2/v2/auth</c>), takes the code on its loopback callback and exchanges it at
///     <c>oauth2.googleapis.com/token</c>. In an SSH session (SSH_CONNECTION set, as the app sets it for a subscription's
///     folder) it keeps the login in <c>antigravity-oauth-token</c> in its folder, else in the system's credential store.
///     With no browser here the callback counts as come; the login always goes to the file, which is how the harness
///     signs agy in.
/// </summary>
public sealed class AgySignIn(Cloud cloud, AgyHome home, ILogger<AgySignIn> logger)
{
    public const string ClientId = "emulated-antigravity-client.apps.googleusercontent.com";
    public const string SshVariable = "SSH_CONNECTION";
    private const string RedirectUri = "http://127.0.0.1:8085/oauth2callback";

    /// <summary>Signs in unless signed in already; false when the exchange failed.</summary>
    public async Task<bool> EnsureAsync()
    {
        if (File.Exists(home.TokenFile)) return true;

        var ssh = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(SshVariable));
        logger.LogInformation("Sign in with Google to use Antigravity.");
        if (ssh)
            logger.LogInformation(
                "Remote session detected: open this URL in a browser on any machine and finish the sign-in there:");
        else
            logger.LogInformation("Opening your browser; if it does not open, visit:");
        logger.LogInformation("https://accounts.google.com/o/oauth2/v2/auth?client_id={ClientId}&response_type=code" +
                              "&redirect_uri={RedirectUri}&scope=openid%20email%20profile", ClientId,
            Uri.EscapeDataString(RedirectUri));

        using var response = await cloud.PostFormAsync(cloud.Map("https://oauth2.googleapis.com/token"),
            new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["code"] = "emulated-code",
                ["client_id"] = ClientId,
                ["redirect_uri"] = RedirectUri
            });
        var tokens = response is { IsSuccessStatusCode: true }
            ? JsonNode.Parse(await response.Content.ReadAsStringAsync()) as JsonObject
            : null;
        var access = tokens?["access_token"]?.GetValue<string>();
        if (tokens is null || access is null)
        {
            logger.LogError("Sign-in failed.");
            return false;
        }

        var expiresIn = tokens["expires_in"]?.GetValue<int>() ?? 3600;
        home.SaveToken(access, tokens["refresh_token"], DateTimeOffset.UtcNow.AddSeconds(expiresIn));
        logger.LogInformation("Signed in.");
        return true;
    }
}
