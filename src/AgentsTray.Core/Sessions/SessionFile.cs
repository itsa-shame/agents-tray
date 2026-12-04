using AgentsTray.Core.IO;
using AgentsTray.Domain;

namespace AgentsTray.Core.Sessions;

public enum SessionStatus
{
    Unknown,
    Busy,
    Idle,

    /// <summary>The agent waits for the user to approve a tool call.</summary>
    Waiting
}

/// <summary>What Claude Code writes to ~/.claude/sessions/&lt;pid&gt;.json while a session runs.</summary>
public sealed record SessionFile(
    int Pid,
    string SessionId,
    string Cwd,
    DateTimeOffset StartedAt,
    long? ProcStart,
    string Name,
    bool NameIsCustom,
    SessionStatus Status,
    string Kind,
    string Entrypoint);

public static class SessionFileParser
{
    public const int MaxTextLength = 200;
    private const int MaxPathLength = 1024;

    public static SessionFile? Parse(string json)
    {
        using var document = JsonRead.TryParse(json);
        if (document is null || !document.RootElement.IsObject()) return null;

        var root = document.RootElement;
        var pid = root.Long("pid");
        var sessionId = root.Str("sessionId");
        if (pid is not (> 0 and <= int.MaxValue) || !Ids.IsSessionId(sessionId)) return null;

        var nameSource = root.Str("nameSource");
        return new SessionFile(
            (int)pid.Value,
            sessionId!,
            CleanPath(root.Str("cwd")),
            FromUnixMilliseconds(root.Long("startedAt")),
            long.TryParse(root.Str("procStart"), out var procStart) ? procStart : null,
            Cap(root.Str("name")),
            nameSource is not null && nameSource != "derived",
            root.Str("status") switch
            {
                "busy" => SessionStatus.Busy,
                "idle" => SessionStatus.Idle,
                _ => SessionStatus.Unknown
            },
            Cap(root.Str("kind")),
            Cap(root.Str("entrypoint")));
    }

    internal static string CleanPath(string? path)
    {
        return path is { Length: > 0 and <= MaxPathLength } && Path.IsPathFullyQualified(path) ? path : "";
    }

    internal static string Cap(string? text)
    {
        return text is null ? "" : text.Length > MaxTextLength ? text[..MaxTextLength] : text;
    }

    private static DateTimeOffset FromUnixMilliseconds(long? milliseconds)
    {
        return milliseconds is >= 0 and <= 253_402_300_799_999
            ? DateTimeOffset.FromUnixTimeMilliseconds(milliseconds.Value)
            : DateTimeOffset.UnixEpoch;
    }
}