using System.Globalization;
using System.Text.RegularExpressions;
using AgentsToolkit.Core.IO;

namespace AgentsToolkit.Core.Services.Subscriptions.Helpers;

/// <summary>"Max 5x", "Pro": the plan of Claude Code's own login. Reads only the plan fields, never tokens.</summary>
public static partial class PlanLabel
{
    public static string? FromCredentials(string json)
    {
        using var document = JsonRead.TryParse(json);
        var oauth = document?.RootElement.Obj("claudeAiOauth");
        var subscription = oauth?.Str("subscriptionType");
        if (string.IsNullOrWhiteSpace(subscription) || subscription.Length > 32) return null;

        var name = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(subscription.ToLowerInvariant());
        var multiplier = oauth?.Str("rateLimitTier") is { } tier ? Multiplier().Match(tier) : Match.Empty;
        return multiplier.Success ? $"{name} {multiplier.Groups[1].Value}" : name;
    }

    public static string? FromCredentialsFile(string path)
    {
        try
        {
            return File.Exists(path) ? FromCredentials(SharedFile.ReadAllText(path)) : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    ///     A Claude folder's sign-in as its .claude.json tells it, on every OS (the credentials may be in the macOS
    ///     Keychain): null when it is not signed in, else its plan (<c>oauthAccount.planDisplayName</c>), "" when that is
    ///     not given. Reads only the account's plan fields.
    /// </summary>
    public static string? FromGlobalConfig(string json)
    {
        using var document = JsonRead.TryParse(json);
        if (document?.RootElement.Obj("oauthAccount") is not { } account) return null;

        var plan = account.Str("planDisplayName")?.Trim();
        return string.IsNullOrEmpty(plan) || plan.Length > 32 ? "" : plan;
    }

    public static string? FromGlobalConfigFile(string path)
    {
        try
        {
            return File.Exists(path) ? FromGlobalConfig(SharedFile.ReadAllText(path)) : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    [GeneratedRegex(@"_(\d{1,3}x)\z")]
    private static partial Regex Multiplier();
}