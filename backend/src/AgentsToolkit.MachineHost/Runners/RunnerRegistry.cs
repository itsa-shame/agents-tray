using System.Collections.Concurrent;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Runners;

/// <summary>
///     The runners attached to the backend, one per open connection: a runner is listed from its attach until its
///     connection closes. A session belongs to the runner whose process is an ancestor of the session's process (the
///     agent itself, or a script in between such as npm's shim); the runner checks that again before it acts.
/// </summary>
/// <param name="parentOf">The parent of a process, null when it is gone or unreadable.</param>
public sealed class RunnerRegistry(Func<int, int?> parentOf)
{
    public int Count => _runners.Count;

    /// <summary>The runners' connections, for the server to close when it ends.</summary>
    public IEnumerable<RpcConnection> Connections => _runners.Keys;

    /// <summary>How far up a session's process the runner is looked for: agent, shim, shell…</summary>
    private const int MaxDepth = 8;

    private readonly ConcurrentDictionary<RpcConnection, RunnerAttach> _runners = new();

    public void Attach(RpcConnection connection, RunnerAttach runner)
    {
        _runners[connection] = runner;
    }

    /// <summary>The runner the connection carried, null when it was none.</summary>
    public RunnerAttach? Detach(RpcConnection connection)
    {
        return _runners.TryRemove(connection, out var runner) ? runner : null;
    }

    public bool IsRunner(RpcConnection connection)
    {
        return _runners.ContainsKey(connection);
    }

    /// <summary>What the runner on the connection said when it attached; null when it carries none.</summary>
    public RunnerAttach? InfoOf(RpcConnection connection)
    {
        return _runners.GetValueOrDefault(connection);
    }

    /// <summary>
    ///     The runner of the session whose process is <paramref name="pid" />, when one is attached and can do
    ///     <paramref name="capability" /> (null: whatever it can do).
    /// </summary>
    public AttachedRunner? Find(int pid, string? capability)
    {
        return FindByProcess(pid, capability);
    }

    /// <summary>
    ///     The local runner that shows the server's session of <paramref name="launch" /> (it wraps the ssh attached to that
    ///     session's tmux, <c>run --machine</c>), when one is attached and can do <paramref name="capability" /> (null:
    ///     whatever it can do); the last one that attached when several show it.
    /// </summary>
    public AttachedRunner? FindRemote(string machineId, string launch, string? capability)
    {
        return _runners
            .Where(entry => entry.Value.Machine == machineId && entry.Value.Launch == launch &&
                            (capability is null || entry.Value.Can.Contains(capability, StringComparer.Ordinal)))
            .OrderByDescending(entry => entry.Value.StartedAt)
            .Select(entry => new AttachedRunner(entry.Value, entry.Key))
            .FirstOrDefault();
    }

    /// <summary>Whether a local runner shows the server's session of <paramref name="launch" />.</summary>
    public bool Shows(string machineId, string launch)
    {
        return FindRemote(machineId, launch, null) is not null;
    }

    /// <summary>
    ///     The launch of the tray's tmux session that the server's runner of <paramref name="pid" /> serves
    ///     (<see cref="RunnerAttach.ServerLaunch" />): on a server's backend, what names the session's launch.
    /// </summary>
    public string? ServerLaunchOf(int pid)
    {
        return _runners.Values.Any(runner => runner.ServerLaunch is not null)
            ? FindByProcess(pid, null)?.Info.ServerLaunch
            : null;
    }

    private AttachedRunner? FindByProcess(int pid, string? capability)
    {
        var byPid = new Dictionary<int, AttachedRunner>();
        foreach (var (connection, runner) in _runners)
            if (capability is null || runner.Can.Contains(capability, StringComparer.Ordinal))
                byPid[runner.Pid] = new AttachedRunner(runner, connection);
        if (byPid.Count == 0) return null;

        var current = pid;
        for (var depth = 0; depth <= MaxDepth; depth++)
        {
            if (byPid.TryGetValue(current, out var found)) return found;

            var parent = parentOf(current);
            if (parent is not > 0 || parent == current) return null;

            current = parent.Value;
        }

        return null;
    }
}
