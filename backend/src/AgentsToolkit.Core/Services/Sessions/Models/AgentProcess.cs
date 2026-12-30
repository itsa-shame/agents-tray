namespace AgentsToolkit.Core.Services.Sessions.Models;

/// <summary>A running process of an agent, as the scanners see it.</summary>
public sealed record AgentProcess(int Pid, DateTime? StartTime, string? Cwd, IReadOnlyList<string>? Arguments)
{
    /// <summary>
    ///     The asked environment variables the process has; null when none were asked for or its environment is not
    ///     readable.
    /// </summary>
    public IReadOnlyDictionary<string, string>? Variables { get; init; }
}