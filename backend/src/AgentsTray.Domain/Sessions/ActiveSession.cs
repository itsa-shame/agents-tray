using AgentsTray.Domain.Agents;

namespace AgentsTray.Domain.Sessions;

/// <summary>A running agent session as the card shows it.</summary>
public sealed record ActiveSession(
    int Pid,
    string SessionId,
    string Title,
    SessionStatus Status,
    string Cwd,
    string AccountId,
    int? ContextPercent,
    long? UsedTokens,
    long? WindowTokens,
    string? Model,
    DateTimeOffset StartedAt,
    long? ProcStart)
{
    public AgentKind Agent { get; init; } = AgentKind.Claude;

    /// <summary>The machine the session runs on; null = this computer. With <see cref="Pid" /> it names the session.</summary>
    public string? MachineId { get; init; }

    public bool Working => Status == SessionStatus.Busy;

    public string FolderName => FolderNameOf(Cwd);

    public static string FolderNameOf(string path)
    {
        var trimmed = path.TrimEnd('\\', '/');
        var name = Path.GetFileName(trimmed);
        return name.Length > 0 ? name : path;
    }
}