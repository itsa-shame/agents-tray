using System.Text.Json;
using System.Text.RegularExpressions;

namespace AgentsTray.Core.Sessions;

/// <summary>How full a Claude session's context window is, estimated from its transcript.</summary>
public static partial class ContextMath
{
    public const long SmallWindow = 200_000;
    public const long LargeWindow = 1_000_000;

    private static readonly string[] PromptFields =
        ["input_tokens", "cache_creation_input_tokens", "cache_read_input_tokens"];

    /// <summary>The context window size for a Claude model, or null for other models.</summary>
    public static long? WindowFor(string? model, long? used)
    {
        if (model is null || !model.StartsWith("claude-", StringComparison.Ordinal))
        {
            return null;
        }

        if (LargeContextModel().IsMatch(model) || model.Contains("[1m]", StringComparison.Ordinal))
        {
            return LargeWindow;
        }

        // A session already past the small window must be running on the large one.
        return used > SmallWindow ? LargeWindow : SmallWindow;
    }

    public static int? Percent(long? used, long? window)
    {
        if (used is null || window is not > 0)
        {
            return null;
        }

        var percent = (int)Math.Round(used.Value * 100.0 / window.Value, MidpointRounding.AwayFromZero);
        return Math.Clamp(percent, 0, 100);
    }

    /// <summary>Tokens in the context: the prompt as sent, cached or not. Output is not counted.</summary>
    public static long UsedTokens(JsonElement usage)
    {
        if (usage.ValueKind != JsonValueKind.Object)
        {
            return 0;
        }

        long total = 0;
        foreach (var field in PromptFields)
        {
            if (usage.TryGetProperty(field, out var value) && value.ValueKind == JsonValueKind.Number
                && value.TryGetInt64(out var count) && count > 0)
            {
                total += count;
            }
        }

        return total;
    }

    // Claude models with a 1M-token context window: Opus/Sonnet 4.6 and later,
    // Haiku 5 and later, and the Fable and Mythos lines.
    [GeneratedRegex(@"^claude-(opus-(4-[6-9]|[5-9])|sonnet-(4-[6-9]|[5-9])|haiku-[5-9]|fable|mythos)")]
    private static partial Regex LargeContextModel();
}
