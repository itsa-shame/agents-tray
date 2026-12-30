namespace AgentsToolkit.WinUI.Components.Settings.Models;

/// <summary>
///     What a search leaves, in navigation order: <see cref="Pages" /> stay in the tree (the hits and the sections
///     above them), <see cref="Hits" /> found something themselves (a section whose title matched brings all its
///     pages), <see cref="Keys" /> are marked. An empty query keeps every page and marks nothing.
/// </summary>
public sealed record SettingsMatch(
    IReadOnlyList<SettingsPageId> Pages,
    IReadOnlyList<SettingsPageId> Hits,
    IReadOnlySet<string> Keys)
{
    public static readonly SettingsMatch None = new([], [], new HashSet<string>());
}