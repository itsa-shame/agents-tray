namespace AgentsToolkit.Domain;

/// <summary>
///     The checks a value read back from storage passes before it becomes part of an item, as config.json reading had
///     them: the settings database's entities read with them, and so does the CLI reading the app's answer about a
///     launch.
/// </summary>
public static class ValueChecks
{
    public const int MaxFolderLength = 1024;

    public const int MaxTerminalAppLength = 260;

    /// <summary>The folder when it is a full path of a sane length; else null.</summary>
    public static string? FullPath(string? folder)
    {
        return folder is { Length: > 0 and <= MaxFolderLength } && Path.IsPathFullyQualified(folder) ? folder : null;
    }

    /// <summary>The text trimmed, when something is left within <paramref name="maxLength" />; else null.</summary>
    public static string? Trimmed(string? text, int maxLength)
    {
        var trimmed = text?.Trim();
        return trimmed is { Length: > 0 } && trimmed.Length <= maxLength ? trimmed : null;
    }

    /// <summary>The text trimmed and cut to <paramref name="maxLength" />; null when nothing is left.</summary>
    public static string? Cut(string? text, int maxLength)
    {
        var trimmed = text?.Trim();
        return trimmed is { Length: > 0 } ? trimmed[..Math.Min(trimmed.Length, maxLength)] : null;
    }
}
