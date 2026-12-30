using System.Globalization;
using System.Text.Json;
using AgentsToolkit.WinUI.TestEngine.Channel;
using AgentsToolkit.WinUI.TestEngine.Services.Models;

namespace AgentsToolkit.WinUI.TestEngine.Commands.Models;

/// <summary>
///     What a <c>waitFor</c> waits for: a state (<c>attached</c>, <c>detached</c>, <c>visible</c>, <c>hidden</c>,
///     <c>enabled</c>, <c>disabled</c>), a text shown exactly or in part, and property values
///     (<c>{"match": {"model.Row.Working": true, "model.Row.PercentText": "40%"}}</c>; a path walks the properties'
///     objects, and a key with dots of its own is found whole).
/// </summary>
public sealed record WaitCondition(
    string State,
    string? Text,
    string? Contains,
    IReadOnlyDictionary<string, JsonElement> Match)
{
    public static readonly string[] States =
        ["attached", "detached", "visible", "hidden", "enabled", "disabled", "actionable"];

    public static WaitCondition From(RpcParams p)
    {
        var state = p.OptionalString("state") ?? "attached";
        if (!States.Contains(state))
            throw EngineException.BadParams($"'state' must be one of {string.Join(", ", States)}.");

        var match = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        if (p.Raw.TryGetProperty("match", out var matchElement) && matchElement.ValueKind != JsonValueKind.Null)
        {
            if (matchElement.ValueKind != JsonValueKind.Object) throw EngineException.BadParams("'match' must be an object.");

            foreach (var entry in matchElement.EnumerateObject()) match[entry.Name] = entry.Value.Clone();
        }

        return new WaitCondition(state, p.OptionalString("text"), p.OptionalString("contains"), match);
    }

    /// <summary>The condition in words, for a timeout's message.</summary>
    public string Describe()
    {
        var parts = new List<string> { State };
        if (Text is not null) parts.Add($"with text '{Text}'");
        if (Contains is not null) parts.Add($"containing '{Contains}'");
        if (Match.Count > 0)
            parts.Add("matching " + string.Join(", ", Match.Select(entry => $"{entry.Key}={entry.Value.GetRawText()}")));

        return string.Join(" ", parts);
    }

    public bool TextMatches(IReadOnlyDictionary<string, object?>? props)
    {
        if (Text is null && Contains is null) return true;
        if (props is null) return false;

        var shown = props.TryGetValue("text", out var own) && own is string ownText ? [ownText] : new List<string>();
        if (props.TryGetValue("texts", out var inner) && inner is IEnumerable<string> innerTexts)
            shown.AddRange(innerTexts);

        return (Text is null || shown.Contains(Text)) &&
               (Contains is null || shown.Any(item => item.Contains(Contains, StringComparison.Ordinal)));
    }

    public bool ValuesMatch(IReadOnlyDictionary<string, object?>? props)
    {
        if (Match.Count == 0) return true;
        if (props is null) return false;

        return Match.All(expected => Resolve(props, expected.Key, out var actual) && Same(expected.Value, actual));
    }

    private static bool Resolve(object? node, string path, out object? value)
    {
        value = null;
        if (node is not IReadOnlyDictionary<string, object?> map) return false;
        if (map.TryGetValue(path, out value)) return true;

        var dot = path.IndexOf('.');
        return dot > 0 && map.TryGetValue(path[..dot], out var child) && Resolve(child, path[(dot + 1)..], out value);
    }

    private static bool Same(JsonElement expected, object? actual)
    {
        return expected.ValueKind switch
        {
            JsonValueKind.Null => actual is null,
            JsonValueKind.True => actual is true,
            JsonValueKind.False => actual is false,
            JsonValueKind.Number => actual is IConvertible convertible && actual is not string and not bool &&
                                    expected.GetDouble().Equals(convertible.ToDouble(CultureInfo.InvariantCulture)),
            JsonValueKind.String => string.Equals(expected.GetString(),
                Convert.ToString(actual, CultureInfo.InvariantCulture), StringComparison.Ordinal),
            _ => false
        };
    }
}
