using System.Text.Json.Nodes;
using AgentsTray.Sandbox.Net;

namespace AgentsTray.Sandbox.Agents.Agy;

/// <summary>
///     The Antigravity CLI's sign-in on start, when it finds no login: it opens Google's consent page
///     (<c>accounts.google.com/o/oauth2/v2/auth</c>), takes the code on its loopback callback and exchanges it at
///     <c>oauth2.googleapis.com/token</c>. In an SSH session (SSH_CONNECTION set, as the app sets it for a subscription's
///     folder) it keeps the login in <c>antigravity-oauth-token</c> in its folder, else in the system's credential store.
///     With no browser here the callback counts as come; the login always goes to the file, which is how the harness
///     signs agy in.
/// </summary>
public sealed class AgySignIn(Cloud cloud, AgyHome home)
{
    public const string ClientId = "emulated-antigravity-client.apps.googleusercontent.com";
    public const string SshVariable = "SSH_CONNECTION";

    /// <summary>Signs in unless signed in already; false when the exchange failed.</summary>
    public async Task<bool> EnsureAsync()
    {
        if (File.Exists(home.TokenFile)) return true;

        var ssh = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(SshVariable));
        Console.WriteLine("Sign in with Google to use Antigravity.");
        Console.WriteLine(ssh
            ? "Remote session detected: open this URL in a browser on any machine and finish the sign-in there:"
            : "Opening your browser; if it does not open, visit:");
        Console.WriteLine($"https://accounts.google.com/o/oauth2/v2/auth?client_id={ClientId}&response_type=code" +
                          "&redirect_uri=http%3A%2F%2F127.0.0.1%3A8085%2Foauth2callback&scope=openid%20email%20profile");

        using var response = await cloud.PostFormAsync(cloud.Map("https://oauth2.googleapis.com/token"),
            new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["code"] = "emulated-code",
                ["client_id"] = ClientId,
                ["redirect_uri"] = "http://127.0.0.1:8085/oauth2callback"
            });
        var tokens = response is { IsSuccessStatusCode: true }
            ? JsonNode.Parse(await response.Content.ReadAsStringAsync()) as JsonObject
            : null;
        var access = tokens?["access_token"]?.GetValue<string>();
        if (tokens is null || access is null)
        {
            Console.Error.WriteLine("Sign-in failed.");
            return false;
        }

        var expiresIn = tokens["expires_in"]?.GetValue<int>() ?? 3600;
        AtomicFile.Write(home.TokenFile, new JsonObject
        {
            ["access_token"] = access,
            ["refresh_token"] = tokens["refresh_token"]?.DeepClone(),
            ["token_type"] = "Bearer",
            ["expiry"] = DateTimeOffset.UtcNow.AddSeconds(expiresIn).ToString("O")
        }.ToJsonString());
        Console.WriteLine("Signed in.");
        return true;
    }
}
