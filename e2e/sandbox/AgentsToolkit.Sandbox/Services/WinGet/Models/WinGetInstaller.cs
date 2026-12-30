namespace AgentsToolkit.Sandbox.Services.WinGet.Models;

/// <summary>
///     One installer of a WinGet manifest: a <c>portable</c> executable, or a <c>zip</c> whose
///     <paramref name="NestedFile" /> is the portable one; <paramref name="Command" /> is the alias it gets in WinGet's
///     Links folder.
/// </summary>
public sealed record WinGetInstaller(
    string Architecture,
    string Type,
    string Url,
    string Sha256,
    string? NestedType,
    string? NestedFile,
    string? Command);
