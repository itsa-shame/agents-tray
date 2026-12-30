namespace AgentsToolkit.Sandbox.Services.Tmux.Models;

/// <summary>What a session's host starts: the program on this disk, its folder on this disk, its environment.</summary>
public sealed record TmuxStart(string File, IReadOnlyList<string> Arguments, string Folder, IReadOnlyDictionary<string, string?> Environment);
