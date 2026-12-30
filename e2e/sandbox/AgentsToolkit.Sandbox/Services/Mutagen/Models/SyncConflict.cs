namespace AgentsToolkit.Sandbox.Services.Mutagen.Models;

/// <summary>A conflict as Mutagen reports it: its root and each side's change there (old and new entry, null for none).</summary>
public sealed record SyncConflict(string Root, SyncEntry? Ancestor, SyncEntry? Alpha, SyncEntry? Beta);
