using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Services.Sessions.Models;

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

    public bool Working => Status == SessionStatus.Busy;

    public string FolderName => FolderNameOf(Cwd);

    public static string FolderNameOf(string path)
    {
        var trimmed = path.TrimEnd('\\', '/');
        var name = Path.GetFileName(trimmed);
        return name.Length > 0 ? name : path;
    }
}