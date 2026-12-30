namespace AgentsToolkit.Core.Services.Sessions.Models;

/// <summary>What the start of a transcript says: the folder it started in and the first typed prompt.</summary>
public sealed record TranscriptHead(string? StartCwd, string? FirstPrompt);