using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Services.Sessions.Claude;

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
            StatusOf(root.Str("status")),
            Cap(root.Str("kind")),
            Cap(root.Str("entrypoint")));
    }

    /// <summary>
    ///     "waiting": Claude Code asked a question or for a permission; "shell": the turn is over and a command it left in
    ///     the background still runs.
    /// </summary>
    private static SessionStatus StatusOf(string? status)
    {
        return status switch
        {
            "busy" => SessionStatus.Busy,
            "idle" or "shell" => SessionStatus.Idle,
            "waiting" => SessionStatus.Waiting,
            _ => SessionStatus.Unknown
        };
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