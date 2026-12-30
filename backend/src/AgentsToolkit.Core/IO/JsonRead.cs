using System.Text.Json;

namespace AgentsToolkit.Core.IO;

/// <summary>Lenient readers for JSON written by other programs: a wrong type reads as missing.</summary>
public static class JsonRead
{
    public static JsonDocument? TryParse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        try
        {
            return JsonDocument.Parse(text);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static bool IsObject(this JsonElement element)
    {
        return element.ValueKind == JsonValueKind.Object;
    }

    public static string? Str(this JsonElement element, string name)
    {
        return element.IsObject() && element.TryGetProperty(name, out var value) &&
               value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    public static long? Long(this JsonElement element, string name)
    {
        return element.IsObject() && element.TryGetProperty(name, out var value) &&
               value.ValueKind == JsonValueKind.Number
               && value.TryGetInt64(out var number)
            ? number
            : null;
    }

    public static double? Num(this JsonElement element, string name)
    {
        return element.IsObject() && element.TryGetProperty(name, out var value) &&
               value.ValueKind == JsonValueKind.Number
               && value.TryGetDouble(out var number) && double.IsFinite(number)
            ? number
            : null;
    }

    public static bool? Bool(this JsonElement element, string name)
    {
        return element.IsObject() && element.TryGetProperty(name, out var value)
                                  && value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? value.GetBoolean()
            : null;
    }

    public static JsonElement? Obj(this JsonElement element, string name)
    {
        return element.IsObject() && element.TryGetProperty(name, out var value) && value.IsObject() ? value : null;
    }
}