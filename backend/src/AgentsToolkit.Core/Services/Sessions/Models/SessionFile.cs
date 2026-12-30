using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Services.Sessions.Models;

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