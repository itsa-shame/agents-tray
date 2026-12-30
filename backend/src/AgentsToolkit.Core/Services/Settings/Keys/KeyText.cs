using System.Security.Cryptography;

namespace AgentsToolkit.Core.Services.Settings.Keys;

/// <summary>A key as text: 64 hex digits.</summary>
internal static class KeyText
{
    private const int Bytes = 32;

    public static string New()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(Bytes));
    }

    /// <summary>The key in what a store printed; null when that is none.</summary>
    public static string? Parse(string? text)
    {
        var key = text?.Trim();
        return key is { Length: Bytes * 2 } && key.All(char.IsAsciiHexDigit) ? key : null;
    }
}
