using AgentsTray.Domain.Config;

namespace AgentsTray.Core.Services.Settings.Helpers;

/// <summary>
///     The folders the "New agent in…" menu offers: where to start an agent and which folder to pin as
///     the default. Folders compare without case, as on Windows; each is listed once, first seen first.
/// </summary>
public static class FolderChoices
{
    /// <summary>Start here: the default folder (pinned, last or home) first, then the last folder and the recent ones.</summary>
    public static IReadOnlyList<string> StartIn(AppConfig config, IReadOnlyList<string> recentFolders)
    {
        return Distinct([config.DefaultFolder, config.LastFolder, .. recentFolders]);
    }

    /// <summary>Pin one of these: the pinned folder, the last folder and the recent ones (home only when it was used).</summary>
    public static IReadOnlyList<string> ToPin(AppConfig config, IReadOnlyList<string> recentFolders)
    {
        return Distinct([config.PinnedFolder, config.LastFolder, .. recentFolders]);
    }

    public static bool Same(string? a, string? b)
    {
        return a is not null && b is not null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }

    private static List<string> Distinct(IEnumerable<string?> folders)
    {
        return folders.OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}