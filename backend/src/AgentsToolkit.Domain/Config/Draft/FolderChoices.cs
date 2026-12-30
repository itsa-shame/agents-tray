using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Domain.Config.Draft;

/// <summary>
///     The folders the "New agent in…" menu offers: where to start an agent and which folder to pin as
///     the default. Folders compare without case, as on Windows; each is listed once, first seen first.
/// </summary>
public static class FolderChoices
{
    /// <summary>
    ///     Start here: the default folder (pinned, last or home) first, then the last folder and the recent ones, the hidden
    ///     ones left out (the default folder never is).
    /// </summary>
    public static IReadOnlyList<string> StartIn(AppConfig config, IReadOnlyList<string> recentFolders)
    {
        return Visible(Distinct([config.DefaultFolder, config.LastFolder, .. recentFolders]), config, config.DefaultFolder);
    }

    /// <summary>
    ///     Pin one of these: the pinned folder, the last folder and the recent ones (home only when it was used), the hidden
    ///     ones left out (the pinned folder never is).
    /// </summary>
    public static IReadOnlyList<string> ToPin(AppConfig config, IReadOnlyList<string> recentFolders)
    {
        return Visible(Distinct([config.PinnedFolder, config.LastFolder, .. recentFolders]), config, config.PinnedFolder);
    }

    /// <summary>
    ///     Every folder "New agent in" knows, the hidden ones too (Settings › Launch › Folders): the default folder first,
    ///     the last and the recent ones, then the hidden ones not among them.
    /// </summary>
    public static IReadOnlyList<string> Known(AppConfig config, IReadOnlyList<string> recentFolders)
    {
        return Distinct([config.DefaultFolder, config.LastFolder, .. recentFolders, .. config.HiddenFolders.Folders]);
    }

    public static bool Same(string? a, string? b)
    {
        return a is not null && b is not null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }

    private static List<string> Distinct(IEnumerable<string?> folders)
    {
        return folders.OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static List<string> Visible(IEnumerable<string> folders, AppConfig config, string? kept)
    {
        return folders.Where(folder => Same(folder, kept) || !config.HiddenFolders.Contains(folder)).ToList();
    }
}