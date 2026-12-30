namespace AgentsToolkit.Core.Services.Installations.Models;

/// <summary>A downloadable Antigravity CLI binary: its version, where it is and its hash (lower-case hex).</summary>
public sealed record AgyBuild(string Version, string Url, string Hash, HashKind HashKind);