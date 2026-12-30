using System.Text.Json;
using AgentsToolkit.WinUI.TestEngine.Services.Models;
using AgentsToolkit.WinUI.TestEngine.Services.Ui.Models;

namespace AgentsToolkit.WinUI.TestEngine.Channel;

/// <summary>A request's <c>params</c> object, read with checks that answer a bad request as InvalidParams.</summary>
public sealed class RpcParams(JsonElement element)
{
    public static RpcParams Empty { get; } = new(JsonDocument.Parse("{}").RootElement.Clone());

    public JsonElement Raw => element;

    public string String(string name)
    {
        return OptionalString(name) ?? throw EngineException.BadParams($"'{name}' is required.");
    }

    public string? OptionalString(string name)
    {
        if (!TryGet(name, out var value)) return null;
        if (value.ValueKind != JsonValueKind.String) throw EngineException.BadParams($"'{name}' must be a string.");

        return value.GetString();
    }

    public int Int(string name, int fallback)
    {
        if (!TryGet(name, out var value)) return fallback;
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number))
            throw EngineException.BadParams($"'{name}' must be an integer.");

        return number;
    }

    public bool? OptionalBool(string name)
    {
        if (!TryGet(name, out var value)) return null;

        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => throw EngineException.BadParams($"'{name}' must be true or false.")
        };
    }

    public IReadOnlyList<string> Strings(string name)
    {
        if (!TryGet(name, out var value)) throw EngineException.BadParams($"'{name}' is required.");
        if (value.ValueKind != JsonValueKind.Array) throw EngineException.BadParams($"'{name}' must be an array.");

        return value.EnumerateArray()
            .Select(item => item.ValueKind == JsonValueKind.String
                ? item.GetString()!
                : throw EngineException.BadParams($"'{name}' must hold strings."))
            .ToList();
    }

    /// <summary>
    ///     The control to act on: <c>{"target": {"window": "settings", "path": ["subscription:work", "rename"]}}</c>, or
    ///     the short form <c>{"target": "settings-ok"}</c> (one id, any window).
    /// </summary>
    public UiTarget Target(string name = "target")
    {
        if (!TryGet(name, out var value)) throw EngineException.BadParams($"'{name}' is required.");

        return value.ValueKind switch
        {
            JsonValueKind.String => UiTarget.Of(value.GetString()!),
            JsonValueKind.Object => ObjectTarget(name, new RpcParams(value)),
            _ => throw EngineException.BadParams($"'{name}' must be an id or an object.")
        };
    }

    private static UiTarget ObjectTarget(string name, RpcParams target)
    {
        var path = target.TryGet("path", out _) ? target.Strings("path") : [target.String("id")];
        if (path.Count == 0 || path.Any(string.IsNullOrWhiteSpace))
            throw EngineException.BadParams($"'{name}.path' must hold ids.");

        return new UiTarget(target.OptionalString("window"), path);
    }

    private bool TryGet(string name, out JsonElement value)
    {
        value = default;
        return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out value) &&
               value.ValueKind != JsonValueKind.Null;
    }
}
