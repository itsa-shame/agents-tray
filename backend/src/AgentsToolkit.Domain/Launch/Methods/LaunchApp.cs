namespace AgentsToolkit.Domain.Launch.Methods;

/// <summary>
///     An app found on this machine that agents can start in (a launch method): a terminal or an IDE.
/// </summary>
/// <param name="Id">Its code (<see cref="LaunchAppIds" />): what the settings store.</param>
/// <param name="Name">Its own name, as the system shows it: "Windows Terminal", "Rider 2026.3".</param>
/// <param name="Path">The program the backend starts, or the app bundle (macOS).</param>
/// <param name="Icon">
///     Where a client reads the app's icon: an executable, an app bundle, an image file (a JetBrains IDE's SVG), or a
///     name in the icon theme (Linux); null = the client's own glyph for the kind.
/// </param>
/// <param name="Version">The app's version when the scan read one.</param>
/// <param name="RestartPending">
///     True while the IDE has not loaded the helper just installed (a JetBrains IDE loads it at its next start): the Method
///     page asks for a restart; null otherwise.
/// </param>
public sealed record LaunchApp(
    string Id,
    LaunchAppKind Kind,
    string Name,
    string Path,
    string? Icon = null,
    string? Version = null,
    LaunchHelperState Helper = LaunchHelperState.NotNeeded,
    bool? RestartPending = null)
{
    public bool IsIde => LaunchAppKinds.IsIde(Kind);
}
