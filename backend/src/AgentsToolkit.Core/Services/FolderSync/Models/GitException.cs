namespace AgentsToolkit.Core.Services.FolderSync.Models;

/// <summary>A git command failed; the message is git's own (its last lines).</summary>
public sealed class GitException(string message) : Exception(message);
