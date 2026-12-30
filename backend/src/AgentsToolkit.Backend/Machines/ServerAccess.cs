using System.Text.Json;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Sessions;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Machines;

/// <summary>
///     What the user has let each server have of this computer's (docs/server-access/PLAN.md), by the launch it was given
///     for: a server has what the launches whose sessions still run were given, and nothing else. A setting of this
///     computer never reaches a server by itself, since another tool's keys would go with it. Kept in a file, so a
///     restart takes nothing from a session that goes on.
/// </summary>
public sealed class ServerAccess
{
    /// <summary>How long a launch may take until its session is seen (a sign-in comes first); then what it was given goes.</summary>
    public static readonly TimeSpan Unseen = TimeSpan.FromMinutes(10);

    /// <summary>
    ///     How long a session is gone before what it was given goes: a server part that was started again names its sessions'
    ///     launches only once their runners are back.
    /// </summary>
    public static readonly TimeSpan Settled = TimeSpan.FromSeconds(10);

    private readonly string? _file;
    private readonly Lock _gate = new();
    private readonly ILogger? _logger;
    private readonly TimeSpan _settled;
    private readonly TimeProvider _time;
    private Kept _kept;

    /// <param name="file">Where it is kept; null: only in memory (a test).</param>
    /// <param name="settled">Another <see cref="Settled" /> (a test).</param>
    public ServerAccess(string? file = null, TimeProvider? time = null, ILogger<ServerAccess>? logger = null,
        TimeSpan? settled = null)
    {
        _settled = settled ?? Settled;
        _file = file;
        _time = time ?? TimeProvider.System;
        _logger = logger;
        _kept = Load();
    }

    /// <summary>What a server may have changed.</summary>
    public event EventHandler? Changed;

    /// <summary>What the server may have now.</summary>
    public ServerAccessAnswer Of(string machineId)
    {
        lock (_gate)
        {
            return Now(machineId);
        }
    }

    /// <summary>The last answer about the server.</summary>
    public ServerAccessAnswer LastOf(string machineId)
    {
        lock (_gate)
        {
            return _kept.Last.GetValueOrDefault(machineId, ServerAccessAnswer.Nothing);
        }
    }

    /// <summary>The user's answer for a launch on the server.</summary>
    public void Give(string machineId, string launch, ServerAccessAnswer answer)
    {
        Change(machineId, () =>
        {
            _kept.Last[machineId] = answer;
            _kept.Launches.RemoveAll(given => given.Launch == launch);
            if (answer != ServerAccessAnswer.Nothing)
                _kept.Launches.Add(new Given(machineId, launch, answer, _time.GetUtcNow(), false));
        });
    }

    /// <summary>The launch did not come to a session: what it was given goes.</summary>
    public void TakeBack(string machineId, string launch)
    {
        Change(machineId, () => _kept.Launches.RemoveAll(given => given.Launch == launch));
    }

    /// <summary>
    ///     The server's sessions as its last answer had them: what was given for a session that ended goes. Asked for a
    ///     connected server only; the sessions of another are not known.
    /// </summary>
    /// <param name="readAt">When the answer came: one from before a launch says nothing of it.</param>
    public void Observe(string machineId, DateTimeOffset readAt, IReadOnlyList<ActiveSession> sessions)
    {
        var running = sessions.Select(session => session.Launch).OfType<string>().ToHashSet(StringComparer.Ordinal);
        Change(machineId, () =>
        {
            var kept = _kept.Launches.Select(given => given.MachineId == machineId ? After(given, readAt, running) : given)
                .OfType<Given>().ToList();
            _kept.Launches.Clear();
            _kept.Launches.AddRange(kept);
        });
    }

    /// <summary>What is left of a grant after an answer; null: it goes.</summary>
    private Given? After(Given given, DateTimeOffset readAt, HashSet<string> running)
    {
        if (running.Contains(given.Launch)) return given with { Seen = true, Gone = null };

        if (readAt <= given.At) return given;

        if (!given.Seen) return readAt - given.At > Unseen ? null : given;

        if (given.Gone is not { } gone) return given with { Gone = readAt };

        return readAt - gone >= _settled ? null : given;
    }

    private void Change(string machineId, Action change)
    {
        bool changed;
        lock (_gate)
        {
            var before = Now(machineId);
            var kept = JsonSerializer.Serialize(_kept);
            change();
            changed = Now(machineId) != before;
            if (JsonSerializer.Serialize(_kept) != kept) Save();
        }

        if (changed) Changed?.Invoke(this, EventArgs.Empty);
    }

    private ServerAccessAnswer Now(string machineId)
    {
        return _kept.Launches.Where(given => given.MachineId == machineId)
            .Aggregate(ServerAccessAnswer.Nothing, (all, given) => all.With(given.Answer));
    }

    /// <summary>A file that cannot be read gives nothing: the user is asked again.</summary>
    private Kept Load()
    {
        try
        {
            if (_file is not null && File.Exists(_file) &&
                JsonSerializer.Deserialize<Kept>(SharedFile.ReadAllText(_file)) is { Last: not null, Launches: not null } kept)
                return kept;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            _logger?.LogWarning(error, "server access: {File} could not be read; no server has anything", _file);
        }

        return new Kept([], []);
    }

    private void Save()
    {
        if (_file is null) return;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            SharedFile.WriteAllTextAtomic(_file, JsonSerializer.Serialize(_kept));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger?.LogWarning(error, "server access: {File} could not be written", _file);
        }
    }

    /// <param name="Seen">An answer had its session.</param>
    /// <param name="Gone">The first answer without it since; null while it runs.</param>
    private sealed record Given(string MachineId, string Launch, ServerAccessAnswer Answer, DateTimeOffset At, bool Seen,
        DateTimeOffset? Gone = null);

    private sealed record Kept(Dictionary<string, ServerAccessAnswer> Last, List<Given> Launches);
}
