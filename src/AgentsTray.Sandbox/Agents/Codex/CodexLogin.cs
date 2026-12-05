using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsTray.Sandbox.Net;

namespace AgentsTray.Sandbox.Agents.Codex;

/// <summary>
///     <c>codex login</c> with ChatGPT. The real one starts a login server on <c>localhost:1455</c>, opens
///     <c>auth.openai.com/oauth/authorize</c> in the browser, takes the code on its callback, exchanges it at
///     <c>auth.openai.com/oauth/token</c> and writes <c>auth.json</c> in CODEX_HOME (<c>~/.codex</c>). With no browser
///     here, the callback counts as come: the code is exchanged with the hub's copy of <c>auth.openai.com</c>, and
///     <c>auth.json</c> is written as Codex writes it (the tokens, the account id from the id token's claims).
/// </summary>
public sealed class CodexLogin(Cloud cloud, CodexHome home)
{
    public const string Issuer = "https://auth.openai.com";
    public const string ClientId = "app_EMoamEEZ73f0CkXaXp7hrann";
    public const int Failed = 1;
    private const string RedirectUri = "http://localhost:1455/auth/callback";

    public async Task<int> RunAsync()
    {
        var verifier = Convert.ToHexStringLower(Guid.NewGuid().ToByteArray()) + Convert.ToHexStringLower(Guid.NewGuid().ToByteArray());
        Console.WriteLine("Starting local login server on http://localhost:1455.");
        Console.WriteLine("If your browser did not open, navigate to this URL to authenticate:");
        Console.WriteLine();
        Console.WriteLine($"{Issuer}/oauth/authorize?response_type=code&client_id={ClientId}" +
                          $"&redirect_uri={Uri.EscapeDataString(RedirectUri)}&scope=openid%20profile%20email%20offline_access");

        using var response = await cloud.PostFormAsync(cloud.Map(Issuer + "/oauth/token"), new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = "emulated-code",
            ["redirect_uri"] = RedirectUri,
            ["client_id"] = ClientId,
            ["code_verifier"] = verifier
        });
        if (response is not { IsSuccessStatusCode: true })
        {
            Console.Error.WriteLine("Login failed: the token exchange did not succeed.");
            return Failed;
        }

        var tokens = JsonNode.Parse(await response.Content.ReadAsStringAsync()) as JsonObject;
        var idToken = tokens?["id_token"]?.GetValue<string>();
        if (tokens is null || idToken is null)
        {
            Console.Error.WriteLine("Login failed: no id token.");
            return Failed;
        }

        AtomicFile.Write(home.AuthFile, new JsonObject
        {
            ["OPENAI_API_KEY"] = null,
            ["tokens"] = new JsonObject
            {
                ["id_token"] = idToken,
                ["access_token"] = tokens["access_token"]?.DeepClone(),
                ["refresh_token"] = tokens["refresh_token"]?.DeepClone(),
                ["account_id"] = AccountId(idToken)
            },
            ["last_refresh"] = DateTimeOffset.UtcNow.ToString("O")
        }.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("Successfully logged in");
        return 0;
    }

    /// <summary>The ChatGPT account id in a JWT's claims (<c>https://api.openai.com/auth</c>), unchecked; null if absent.</summary>
    public static string? AccountId(string jwt)
    {
        var parts = jwt.Split('.');
        if (parts.Length < 2) return null;

        try
        {
            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
            var claims = JsonNode.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)));
            return claims?["https://api.openai.com/auth"]?["chatgpt_account_id"]?.GetValue<string>();
        }
        catch (Exception error) when (error is FormatException or JsonException or InvalidOperationException)
        {
            return null;
        }
    }
}
