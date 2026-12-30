using AgentsToolkit.Core.Services.Settings;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Core.Services.Toolkit;
using AgentsToolkit.Core.Services.Toolkit.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Files;
using AgentsToolkit.Core.Services.Toolkit.Local;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.MachineHost;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Toolkit;

/// <summary>
///     This computer's shared toolkit (docs/shared-toolkit/PLAN.md, K4, K5): while it is enabled, a pass runs at the
///     backend's first client, whenever the setting or this computer's subscriptions change, two seconds after the last
///     change in a connected folder of this computer, when a server's link comes up, and every minute while a server is
///     linked. A pass takes this computer's connected folders and the linked servers' (<see cref="ServerToolkitFolders" />).
///     One pass at a time; one asked while another runs follows it once. Each pass is told to the clients
///     (<see cref="Changed" />).
/// </summary>
/// <param name="servers">The servers' folders; null where no server is followed.</param>
internal sealed partial class ToolkitHost(
    AppState state,
    ISettingsService settings,
    ToolkitFolders folders,
    ToolkitSync sync,
    TimeProvider time,
    ILogger<ToolkitHost> logger,
    ServerToolkitFolders? servers = null) : IDisposable
{
    public ToolkitInfo Info
    {
        get
        {
            lock (_gate)
            {
                return _info;
            }
        }
    }

    public event EventHandler<ToolkitInfo>? Changed;

    /// <summary>How long a connected folder stays quiet after a change before a pass reads it.</summary>
    public static readonly TimeSpan Quiet = TimeSpan.FromSeconds(2);

    /// <summary>How often a pass looks at the servers' folders, which no watch here follows.</summary>
    public static readonly TimeSpan ServerPoll = TimeSpan.FromMinutes(1);

    private readonly Lock _gate = new();
    private readonly SemaphoreSlim _passes = new(1, 1);
    private ToolkitInfo _info = new();
    private Timer? _poll;
    private bool _queued;
    private string? _signature;
    private bool _started;
    private ToolkitWatch? _watch;

    public void Dispose()
    {
        _poll?.Dispose();
        _watch?.Dispose();
        _passes.Dispose();
    }

    /// <summary>The backend has a client: old backups go, and the toolkit follows its folders from now on.</summary>
    public void Start()
    {
        lock (_gate)
        {
            if (_started) return;

            _started = true;
            _watch = new ToolkitWatch(Quiet, RequestPass);
            _poll = new Timer(_ => PollServers(), null, ServerPoll, ServerPoll);
        }

        _ = Task.Run(PruneBackups);
        _ = Task.Run(KeepHistory);
        state.Changed += (_, _) =>
        {
            if (Signature() != _signature) RequestPass();
        };
        if (servers is not null) servers.LinksChanged += (_, _) => RequestPass();
        Publish(Info with { Enabled = settings.Config.SharedToolkit, LastChange = LastChange() });
        RequestPass();
    }

    /// <summary>A pass soon, off the caller's thread.</summary>
    public void RequestPass()
    {
        lock (_gate)
        {
            if (_queued) return;

            _queued = true;
        }

        _ = Task.Run(async () =>
        {
            await _passes.WaitAsync().ConfigureAwait(false);
            try
            {
                lock (_gate)
                {
                    _queued = false;
                }

                Pass(null);
            }
            finally
            {
                _passes.Release();
            }
        });
    }

    /// <summary>The set's entries now.</summary>
    public IReadOnlyList<ToolkitItem> Entries => sync.Entries();

    /// <summary>A pass now, waited for: what a server was let have is there when its agent starts.</summary>
    public async Task PassAsync()
    {
        await _passes.WaitAsync().ConfigureAwait(false);
        try
        {
            await Task.Run(() => Pass(null)).ConfigureAwait(false);
        }
        finally
        {
            _passes.Release();
        }
    }

    /// <summary>
    ///     What a merge would do: the first one, or a subscription (<paramref name="machineId" />, <paramref name="joining" />)
    ///     joining the enabled toolkit.
    /// </summary>
    /// <exception cref="IOException">The toolkit's own files cannot be read.</exception>
    public ToolkitPreviewInfo Preview(string? machineId, string? joining, IReadOnlyDictionary<string, string>? choices)
    {
        var enabled = settings.Config.SharedToolkit;
        var folders = All(enabled ? machineId : null, enabled ? joining : null, enabled);
        return ToolkitInfoMap.Preview(sync.Preview(folders, choices, !enabled));
    }

    /// <summary>The first merge, then the setting; nothing changes while a conflict has no choice.</summary>
    public async Task<ToolkitMergeResult> EnableAsync(IReadOnlyDictionary<string, string> choices)
    {
        await _passes.WaitAsync().ConfigureAwait(false);
        try
        {
            if (settings.Config.SharedToolkit) return new ToolkitMergeResult(true, Info.Conflicts) { Info = Info };

            sync.Clear();
            // The servers are claimed once the merge is done: a refused one leaves them as they were.
            var connected = All(claim: false);
            var result = sync.Run(connected, choices, true);
            if (!result.Done)
            {
                sync.Clear();
                return new ToolkitMergeResult(false, ToolkitInfoMap.Conflicts(result.Conflicts));
            }

            settings.SetSharedToolkit(true);
            servers?.ClaimAll();
            var info = Passed(result, connected);
            return new ToolkitMergeResult(true, info.Conflicts) { Info = info };
        }
        finally
        {
            _passes.Release();
        }
    }

    /// <summary>The setting off and the toolkit forgotten; the folders keep what they hold (docs/shared-toolkit/PLAN.md, U7, K9).</summary>
    public async Task<ToolkitInfo> DisableAsync()
    {
        await _passes.WaitAsync().ConfigureAwait(false);
        try
        {
            settings.SetSharedToolkit(false);
            sync.Disable();
            servers?.Disable();
            _watch?.Watch([]);
            _signature = Signature();
            return Publish(new ToolkitInfo { LastChange = LastChange() });
        }
        finally
        {
            _passes.Release();
        }
    }

    /// <summary>A pass with the chosen variants.</summary>
    public async Task<ToolkitInfo> ResolveAsync(IReadOnlyDictionary<string, string> choices)
    {
        await _passes.WaitAsync().ConfigureAwait(false);
        try
        {
            Pass(choices);
            return Info;
        }
        finally
        {
            _passes.Release();
        }
    }

    /// <summary>
    ///     A subscription of any machine connected or taken off; <paramref name="setFlag" /> changes its switch where it
    ///     lives. Connected while the toolkit is enabled, its folder joins it as a merge first; taken off, its marks are
    ///     forgotten and its folder keeps what it holds.
    /// </summary>
    /// <exception cref="BackendException">A conflict of the joining folder has no choice.</exception>
    public async Task<AccountsChange> SetConnectedAsync(string? machineId, string id, bool connected,
        IReadOnlyDictionary<string, string>? choices, Func<bool, Task<AccountsChange>> setFlag)
    {
        var folderId = FolderId(machineId, id);
        // A server that may not have the toolkit keeps the switch for later: nothing is merged with it now.
        var away = !MachineIds.IsLocal(machineId) && servers?.Allows(machineId!) != true;
        if (!connected || !settings.Config.SharedToolkit || away)
        {
            var change = await setFlag(connected).ConfigureAwait(false);
            if (change.IsOk && !connected) sync.Forget(folderId);
            return change;
        }

        await _passes.WaitAsync().ConfigureAwait(false);
        try
        {
            var joined = All(machineId, id);
            if (joined.All(folder => folder.Id != folderId))
                throw new BackendException(BackendErrorCode.InvalidArgument,
                    "The subscription's folder is not there, or its machine is not linked.");

            var result = sync.Run(joined, choices, true, ToolkitHistoryCause.Join);
            if (!result.Done)
                throw new BackendException(BackendErrorCode.InvalidArgument,
                    "The subscription's folder has entries that differ from the toolkit's: choose a variant for each first.");

            var change = await setFlag(true).ConfigureAwait(false);
            Passed(result, joined);
            return change;
        }
        finally
        {
            _passes.Release();
        }
    }

    /// <summary>A pass over the connected folders; called while holding <see cref="_passes" />.</summary>
    private void Pass(IReadOnlyDictionary<string, string>? choices)
    {
        _signature = Signature();
        if (!settings.Config.SharedToolkit)
        {
            _watch?.Watch([]);
            Publish(new ToolkitInfo { LastChange = LastChange() });
            return;
        }

        Publish(Info with { Enabled = true, Busy = true });
        try
        {
            var connected = All();
            Passed(sync.Run(connected, choices), connected);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogError(error, "toolkit: the pass could not run");
            Publish(Info with { Busy = false, Error = error.Message });
        }
    }

    /// <summary>This computer's connected folders and the linked servers'; the joining subscription's too.</summary>
    /// <param name="claim">Whether the servers become this computer's (<see cref="ServerToolkitFolders.Connected" />).</param>
    private List<IToolkitFolder> All(string? machineId = null, string? joining = null, bool claim = true)
    {
        var local = MachineIds.IsLocal(machineId);
        var all = new List<IToolkitFolder>(folders.Connected(local ? joining : null));
        if (servers is not null)
            all.AddRange(servers.Connected(!local && joining is not null ? (machineId!, joining) : null, claim));
        return all;
    }

    /// <summary>The watch follows this computer's folders a pass took, and the clients learn what it did.</summary>
    private ToolkitInfo Passed(ToolkitPassResult result, IReadOnlyList<IToolkitFolder> connected)
    {
        _signature = Signature();
        _watch?.Watch(ToolkitFolders.Watched(connected.OfType<LocalToolkitFolder>().ToList()));
        return Publish(ToolkitInfoMap.Of(true, result, connected.Select(folder => folder.Id).ToList(), time.GetUtcNow())
            with { LastChange = LastChange() });
    }

    private void PollServers()
    {
        if (settings.Config.SharedToolkit && servers?.Any() == true) RequestPass();
    }

    private string FolderId(string? machineId, string id)
    {
        return MachineIds.IsLocal(machineId) ? folders.IdOf(id) : $"{machineId}/{id}";
    }

    private ToolkitInfo Publish(ToolkitInfo given)
    {
        var info = given with { Foreign = servers?.Foreign.Order(StringComparer.Ordinal).ToList() ?? [] };
        lock (_gate)
        {
            _info = info;
        }

        Changed?.Invoke(this, info);
        return info;
    }

    /// <summary>What the passes depend on beside the folders' files: the setting and this computer's connected subscriptions.</summary>
    private string Signature()
    {
        return (settings.Config.SharedToolkit ? "on" : "off") + "|" + string.Join(',', state.Accounts.Accounts
            .Where(account => account.IsLocal)
            .Select(account => $"{account.Agent}:{account.Id}:{(account.SharedToolkit ? 1 : 0)}"));
    }

    private void PruneBackups()
    {
        try
        {
            var removed = ToolkitBackups.Prune(state.Paths.SyncBackupsDir, time.GetUtcNow());
            if (removed > 0) logger.LogInformation("toolkit: removed {Count} backups older than 30 days", removed);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(error, "toolkit: old backups could not be removed");
        }
    }
}
