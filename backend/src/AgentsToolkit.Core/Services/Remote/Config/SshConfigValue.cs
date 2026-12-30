using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.Remote.Config;

/// <summary>
///     A value as ssh's configuration parser reads it back unchanged, in the tray's configuration file or in an
///     <c>-o</c> option: in double quotes when it holds a space or a character the parser treats specially, <c>%</c>
///     doubled where ssh expands its <c>%</c> tokens, a Windows path with forward slashes (the parser takes a backslash
///     as an escape). Null for a value that cannot be written so (a double quote, a backslash on macOS or Linux, a
///     control character, <c>${</c>, which ssh expands as a variable).
/// </summary>
public static class SshConfigValue
{
    private const string NeedsQuotes = " #'=";

    /// <param name="expandsTokens">Whether ssh expands <c>%</c> tokens in this keyword's value (IdentityFile, HostName…).</param>
    public static string? Of(string value, bool expandsTokens)
    {
        if (value.Length == 0 || value.Any(char.IsControl) || value.Contains('"') || value.Contains('\\') ||
            value.Contains("${", StringComparison.Ordinal)) return null;

        var text = expandsTokens ? value.Replace("%", "%%", StringComparison.Ordinal) : value;
        return text.Any(NeedsQuotes.Contains) ? $"\"{text}\"" : text;
    }

    /// <summary>A path of <paramref name="os" />: on Windows its backslashes become forward slashes first.</summary>
    public static string? Path(string path, HostOs os, bool expandsTokens)
    {
        return Of(os == HostOs.Windows ? path.Replace('\\', '/') : path, expandsTokens);
    }
}
