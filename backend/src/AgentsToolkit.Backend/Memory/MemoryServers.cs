using System.Collections.Concurrent;
using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Core.Services.Memory.Servers;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Core.Services.Remote;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Core.Services.ServerSetup.Abstractions;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Memory;

/// <summary>
///     The servers' part of the shared memory, followed from this computer (docs/shared-memory/PLAN.md, stage M3): for
///     every connected server, while shared memory is enabled and the store runs here, the store's build is brought
///     there (uploaded once per version), the server gets a key of its own and the port its relay forwards, and the
///     routes of its folder copies. When shared memory is disabled the server's link is removed and its key revoked. A
///     server whose store does not answer through the forward gets another port with its next link. One server is
///     worked on by one step at a time; a failure is logged, kept in the server's state and tried again at the next
///     change.
/// </summary>
internal sealed class MemoryServers
{
    /// <summary>A server's part changed (<c>machines.changed</c>).</summary>
    public event EventHandler? Changed;

    /// <summary>How long the archive's upload may take.</summary>
    private static readonly TimeSpan UploadLimit = TimeSpan.FromMinutes(10);

    /// <summary>How long a step of the store's own program may take here.</summary>
    private static readonly TimeSpan KeyLimit = TimeSpan.FromSeconds(30);

    /// <summary>How long a server's part may take to answer.</summary>
    private static readonly TimeSpan AnswerLimit = TimeSpan.FromMinutes(2);

    /// <summary>How many other ports are tried for one server before it is left unreachable until the next change.</summary>
    private const int MaxPortTries = 3;

    private readonly ServerAccess _access;
    private readonly MemoryArchiveFetch _archives;
    private readonly MemoryFiles? _files;
    private readonly Func<IReadOnlyList<FolderState>> _folders;
    private readonly MemoryForwards _forwards;
    private readonly MemoryKeys? _keys;
    private readonly MachineLinks _links;
    private readonly ILogger _logger;
    private readonly MemoryHost _memory;
    private readonly MemoryProjectNames? _names;
    private readonly ConcurrentDictionary<string, int> _portTries = new(StringComparer.Ordinal);
    private readonly IRemoteService _remote;
    private readonly MemoryServersFile _servers;
    private readonly ISshRunner _ssh;
    private readonly ConcurrentDictionary<string, MachineMemory> _states = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Task> _work = new(StringComparer.Ordinal);
    private string _mapped = "";
    private string _stage = "";

    /// <param name="files">The store's files on this computer; null where it has no build.</param>
    /// <param name="folders">The folder mappings as they stand.</param>
    /// <param name="access">Which servers the user has let have the memory.</param>
    /// <param name="archivesFolder">A folder holding the store's archives (tests, offline use); null: the download.</param>
    public MemoryServers(MemoryHost memory, MachineLinks links, MemoryForwards forwards, MemoryServersFile servers,
        MemoryFiles? files, IRemoteService remote, ISshRunner ssh, Func<IReadOnlyList<FolderState>> folders,
        string? archivesFolder, ServerAccess access, ILogger<MemoryServers> logger)
    {
        _access = access;
        _memory = memory;
        _links = links;
        _forwards = forwards;
        _servers = servers;
        _files = files;
        _remote = remote;
        _ssh = ssh;
        _folders = folders;
        _logger = logger;
        _archives = new MemoryArchiveFetch(files?.StagingDir ?? "", archivesFolder);
        if (files is not null)
        {
            var runner = new ProcessCommandRunner(KeyLimit);
            _keys = new MemoryKeys(files, runner);
            _names = new MemoryProjectNames(files, runner);
        }
    }

    /// <summary>What the server last said of its part; null before its first answer and for a server that is not connected.</summary>
    public MachineMemory? StateOf(string serverId)
    {
        return _states.GetValueOrDefault(serverId);
    }

    /// <summary>
    ///     The store was emptied, and the servers' keys went with it: none is remembered, so each connected server
    ///     gets a new one at the store's next start.
    /// </summary>
    public void ForgetKeys()
    {
        foreach (var id in _servers.Ids) _servers.SetCredential(id, null);
        _portTries.Clear();
    }

    /// <summary>From now on every server follows its link, the store's state here and the folder mappings.</summary>
    public void Start()
    {
        _links.StateChanged += (_, _) => SyncAll();
        _access.Changed += (_, _) => SyncAll();
        _memory.Changed += (_, info) =>
        {
            // The store's steps, not every tick of its download.
            var stage = $"{info.Enabled}:{info.State}:{info.Url}";
            if (Interlocked.Exchange(ref _stage, stage) != stage) SyncAll();
        };
        SyncAll();
    }

    /// <summary>
    ///     The folder mappings said something: when a mapping came or went (not at every state of a sync), the servers'
    ///     routes follow.
    /// </summary>
    public void FoldersChanged()
    {
        var mapped = string.Join('|', _folders().Select(folder => $"{folder.MachineId}>{folder.LocalFolder}>{folder.ServerFolder}")
            .Order(StringComparer.Ordinal));
        if (Interlocked.Exchange(ref _mapped, mapped) != mapped) SyncAll();
    }

    private void SyncAll()
    {
        var connections = _links.All;
        foreach (var connection in connections) Queue(connection.Server.Id, () => SyncAsync(connection));

        // A server that was removed or cleaned: its key is revoked once the store can be asked, its port forgotten.
        var stored = connections.Select(connection => connection.Server.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var gone in _servers.Ids.Where(id => !stored.Contains(id))) Queue(gone, () => Forget(gone));
    }

    private Task Forget(string serverId)
    {
        _portTries.TryRemove(serverId, out _);
        if (_states.TryRemove(serverId, out _)) Changed?.Invoke(this, EventArgs.Empty);
        if (_servers.CredentialOf(serverId) is null)
        {
            _servers.Remove(serverId);
            return Task.CompletedTask;
        }

        if (_memory.Info.State != MemoryState.Running) return Task.CompletedTask;

        try
        {
            Revoke(serverId);
            _servers.Remove(serverId);
        }
        catch (MemoryException error)
        {
            // Left for the next time the store runs: the id stays in the file.
            _logger.LogWarning("memory: the key of the removed server {Id} was not revoked: {Message}", serverId,
                error.Message);
        }

        return Task.CompletedTask;
    }

    /// <summary>One step after another for a server; a step's failure never reaches the next.</summary>
    private void Queue(string serverId, Func<Task> step)
    {
        lock (_work)
        {
            _work[serverId] = _work.TryGetValue(serverId, out var earlier)
                ? earlier.ContinueWith(_ => RunAsync(serverId, step), TaskScheduler.Default).Unwrap()
                : Task.Run(() => RunAsync(serverId, step));
        }
    }

    private async Task RunAsync(string serverId, Func<Task> step)
    {
        try
        {
            await step().ConfigureAwait(false);
        }
        catch (Exception error) when (error is BackendException or MemoryException or IOException
                                          or UnauthorizedAccessException or OperationCanceledException
                                          or SshException or ArgumentException)
        {
            _logger.LogWarning("memory: server {Id}: {Message}", serverId, error.Message);
            Set(serverId, (StateOf(serverId) ?? MachineMemory.None) with { Error = error.Message });
        }
    }

    private async Task SyncAsync(ServerConnection connection)
    {
        var id = connection.Server.Id;
        if (connection.Link is not { } link)
        {
            if (_states.TryRemove(id, out _)) Changed?.Invoke(this, EventArgs.Empty);
            return;
        }

        using var limit = new CancellationTokenSource(AnswerLimit);
        var part = link.Host.Memory;
        var info = _memory.Info;
        var state = await part.StateAsync(limit.Token).ConfigureAwait(false);
        var allowed = _access.Of(id).Memory;
        if (!info.Enabled || !allowed)
        {
            if (state.Connected) state = await part.DisconnectAsync(limit.Token).ConfigureAwait(false);
            if (info.State == MemoryState.Running) Revoke(id);
            Set(id, state);
            // A link made while the server might have the memory still leads to the store.
            if (!allowed && _forwards.Given(id) is not null) connection.Reconnect();
            return;
        }

        if (info.State != MemoryState.Running || _keys is null)
        {
            Set(id, state);
            return;
        }

        // A link made before the store's port was known, or with a port that changed since: the next one carries it.
        if (_forwards.Wanted(id) is not { } forward || _forwards.Given(id) != forward)
        {
            Set(id, state);
            connection.Reconnect();
            return;
        }

        if (state.Version != MemoryRelease.Version)
        {
            // The upload has its own, longer limit: a slow line must not be cut by the limit of an answer.
            using var sending = new CancellationTokenSource(UploadLimit + AnswerLimit);
            state = await InstallAsync(connection, link, state, sending.Token).ConfigureAwait(false);
        }

        using var linking = new CancellationTokenSource(AnswerLimit);
        var routes = Routes(id);
        if (state.Connected && _servers.CredentialOf(id) is not null)
        {
            state = await part.ConnectAsync(forward.RemotePort, null, routes, linking.Token).ConfigureAwait(false);
        }
        else
        {
            Revoke(id);
            var key = _keys.Issue(id);
            _servers.SetCredential(id, key.CredentialId);
            state = await part.ConnectAsync(forward.RemotePort, key.Token, routes, linking.Token).ConfigureAwait(false);
            _logger.LogInformation("memory: server {Id} got its key and port {Port}", id, forward.RemotePort);
        }

        Set(id, state);
        if (state.Reachable)
        {
            _portTries.TryRemove(id, out _);
            return;
        }

        // The store runs here and the relay asked for the forward, yet nothing answers there: the port is taken.
        if (_portTries.AddOrUpdate(id, 1, (_, tries) => tries + 1) > MaxPortTries) return;

        var next = _servers.NextPortOf(id);
        _logger.LogWarning("memory: server {Id} does not reach the store through port {Port}; trying {Next}", id,
            forward.RemotePort, next);
        connection.Reconnect();
    }

    /// <summary>The store's build of the server's system brought here, sent there and unpacked by the server's part.</summary>
    private async Task<MachineMemory> InstallAsync(ServerConnection connection, ServerLink link, MachineMemory state,
        CancellationToken cancel)
    {
        var archive = MemoryRelease.Named(state.Archive) ?? throw new MemoryException(MemoryProblem.Unsupported,
            "The shared memory's store has no build for this server's system.");
        var file = await _archives.EnsureAsync(archive, cancel).ConfigureAwait(false);
        var spec = _remote.ServerCommand(connection.Server, MemoryUploadCommand.For(archive));
        _logger.LogInformation("memory: sending {Archive} to server {Id}", archive.FileName, connection.Server.Id);
        var sent = await _ssh.RunAsync(spec, async (stdin, stop) =>
        {
            await using var source = File.OpenRead(file);
            await source.CopyToAsync(stdin, stop).ConfigureAwait(false);
        }, _ => { }, UploadLimit, "memory upload", line => line, cancel).ConfigureAwait(false);
        var staged = MemoryUploadCommand.StagedFolder(sent.Lines);
        if (sent.ExitCode != 0 || staged is null)
            throw new MemoryException(MemoryProblem.Install,
                $"The store's build did not reach the server (exit {sent.ExitCode}): {sent.Errors.Trim()}");

        using var unpack = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        return await link.Host.Memory.InstallAsync(staged, unpack.Token).ConfigureAwait(false);
    }

    /// <summary>The server's copies with the project each local folder has in the store.</summary>
    private List<MemoryRoute> Routes(string serverId)
    {
        return _folders().Where(folder => folder.MachineId == serverId && folder.ServerFolder.Length > 0)
            .Select(folder => new MemoryRoute(folder.ServerFolder, _names!.Of(folder.LocalFolder)))
            .ToList();
    }

    /// <summary>The server's key revoked, when it has one and the store can be asked.</summary>
    private void Revoke(string serverId)
    {
        if (_keys is null || _servers.CredentialOf(serverId) is not { } credential) return;

        _keys.Revoke(credential);
        _servers.SetCredential(serverId, null);
        _logger.LogInformation("memory: revoked the key of server {Id}", serverId);
    }

    private void Set(string serverId, MachineMemory state)
    {
        var before = _states.GetValueOrDefault(serverId);
        _states[serverId] = state;
        if (before != state) Changed?.Invoke(this, EventArgs.Empty);
    }
}
