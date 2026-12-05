using System.Text.Json.Nodes;
using AgentsTray.Sandbox.Net;

namespace AgentsTray.Sandbox.Agents.Claude;

/// <summary>
///     <c>claude setup-token</c>: a long-lived token for a subscription. The real one opens Claude's authorize page
///     (<c>claude.ai/oauth/authorize</c>), waits for the code the page shows to be pasted, exchanges it at
///     <c>platform.claude.com/v1/oauth/token</c> and prints the token. The page is only printed here; a code pasted on
///     the input is exchanged with the hub's copy of <c>platform.claude.com</c>, and closed input ends it, as Ctrl+D does.
/// </summary>
public sealed class ClaudeSetupToken(Cloud cloud, TextReader input)
{
    public const string ClientId = "9d1c250a-e61b-44d9-88ed-5944d1962f5e";
    public const int Cancelled = 1;
    private const string RedirectUri = "https://platform.claude.com/oauth/code/callback";

    public async Task<int> RunAsync()
    {
        Console.WriteLine("This will guide you through long-lived (1-year) authentication token setup for your Claude account.");
        Console.WriteLine();
        Console.WriteLine("Browser didn't open? Use the url below to sign in:");
        Console.WriteLine();
        Console.WriteLine($"https://claude.ai/oauth/authorize?code=true&client_id={ClientId}&response_type=code" +
                          $"&redirect_uri={Uri.EscapeDataString(RedirectUri)}&scope=user%3Ainference");
        Console.WriteLine();
        Console.Write("Paste code here if prompted > ");
        var code = (await input.ReadLineAsync())?.Trim();
        if (string.IsNullOrEmpty(code))
        {
            Console.WriteLine();
            Console.Error.WriteLine("Cancelled.");
            return Cancelled;
        }

        using var response = await cloud.PostJsonAsync(cloud.Map("https://platform.claude.com/v1/oauth/token"),
            new JsonObject
            {
                ["grant_type"] = "authorization_code",
                ["code"] = code,
                ["redirect_uri"] = RedirectUri,
                ["client_id"] = ClientId
            });
        var token = response is { IsSuccessStatusCode: true }
            ? JsonNode.Parse(await response.Content.ReadAsStringAsync())?["access_token"]?.GetValue<string>()
            : null;
        if (token is null)
        {
            Console.Error.WriteLine("OAuth error: the code could not be exchanged.");
            return Cancelled;
        }

        Console.WriteLine("✓ Long-lived authentication token created successfully!");
        Console.WriteLine();
        Console.WriteLine("Your OAuth token (valid for 1 year):");
        Console.WriteLine();
        Console.WriteLine(token);
        Console.WriteLine();
        Console.WriteLine("Store this token securely. You won't be able to see it again.");
        return 0;
    }
}
