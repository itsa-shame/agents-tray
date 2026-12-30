using System.Windows.Input;

namespace AgentsToolkit.WinUI.Components.Folders.ViewModels;

/// <summary>
///     A file conflict, or a branch or tag that moved on both sides: its path or ref, what happened, and the two ways to
///     resolve it (each command takes <see cref="Key" />: a path, or <c>ref:</c> and the ref).
/// </summary>
public sealed record ConflictRow(
    string Key,
    string Name,
    string Text,
    string KeepLocalText,
    string KeepServerText,
    ICommand KeepLocal,
    ICommand KeepServer)
{
    public bool IsRef => Key.StartsWith(RefPrefix, StringComparison.Ordinal);

    /// <summary>The control id: <c>conflict:&lt;path&gt;</c> or <c>diverged:&lt;ref&gt;</c>.</summary>
    public string Id => IsRef ? "diverged:" + Key[RefPrefix.Length..] : "conflict:" + Key;

    public const string RefPrefix = "ref:";
}
