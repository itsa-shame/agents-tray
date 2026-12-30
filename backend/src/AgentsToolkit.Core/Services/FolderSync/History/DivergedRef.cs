namespace AgentsToolkit.Core.Services.FolderSync.History;

/// <summary>A ref both sides changed since the last exchange, to different values (null: deleted there).</summary>
public sealed record DivergedRef(string Ref, string? Local, string? Server);
