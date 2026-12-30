using System.Security.Cryptography;

namespace AgentsToolkit.Core.Services.ServerSetup.Sessions;

/// <summary>
///     The open setup sessions, in memory only, by a random id: opened by a probe, named by setUp and clean, ended by
///     setUp's end (any result), a failed step, a cancel, <c>machines.endSession</c>, or after
///     <see cref="Lifetime" /> (the askpass vault's own limit). Ending one forgets its password.
/// </summary>
public sealed class SetupSessions(TimeProvider clock)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    private const int IdBytes = 16;

    private readonly Dictionary<string, SetupSession> _sessions = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();

    /// <summary>A new id, for the session about to open.</summary>
    public static string NewId()
    {
        return Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(IdBytes));
    }

    /// <summary>When a session opened now ends at the latest.</summary>
    public DateTimeOffset Deadline()
    {
        return clock.GetUtcNow() + Lifetime;
    }

    public void Open(SetupSession session)
    {
        lock (_gate)
        {
            DropExpired();
            _sessions[session.Id] = session;
        }
    }

    /// <summary>The session; null when there is none of that id or it has expired (its password then forgotten).</summary>
    public SetupSession? Find(string id)
    {
        lock (_gate)
        {
            DropExpired();
            return _sessions.GetValueOrDefault(id);
        }
    }

    /// <summary>
    ///     The session changed (its probe, after a clean through it), its password kept; false when there is none of that
    ///     id or it has expired.
    /// </summary>
    public bool Update(string id, Func<SetupSession, SetupSession> change)
    {
        lock (_gate)
        {
            DropExpired();
            if (!_sessions.TryGetValue(id, out var session)) return false;

            _sessions[id] = change(session);
            return true;
        }
    }

    /// <summary>The session ended and its password forgotten; false when there was none.</summary>
    public bool End(string id)
    {
        SetupSession? session;
        lock (_gate)
        {
            if (!_sessions.Remove(id, out session)) return false;
        }

        session.Dispose();
        return true;
    }

    private void DropExpired()
    {
        var now = clock.GetUtcNow();
        foreach (var expired in _sessions.Values.Where(session => session.Until <= now).ToList())
        {
            _sessions.Remove(expired.Id);
            expired.Dispose();
        }
    }
}
