namespace AgentsTray.Core.Services.Settings.Models;

/// <summary>Where new agents start: always <see cref="Folder" />, or the last used folder when it is null.</summary>
public sealed record FolderPin(string? Folder);