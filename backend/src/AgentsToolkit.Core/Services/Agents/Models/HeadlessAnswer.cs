namespace AgentsToolkit.Core.Services.Agents.Models;

/// <summary>What an agent's output says about a headless run: its session, and the answer or the error.</summary>
public sealed record HeadlessAnswer(string? SessionId, string? Text, string? Error);
