using AgentsTray.Core.Services.Settings;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Core.Services.Subscriptions;
using AgentsTray.Core.Services.Toolkit;
using AgentsTray.Core.Services.Toolkit.Files;
using AgentsTray.Core.Services.Toolkit.Local;
using AgentsTray.Core.Services.Toolkit.Models;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Toolkit;
using AgentsTray.MachineHost.Errors;
using AgentsTray.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Backend.Toolkit;

/// <summary>
///     This computer's shared toolkit (docs/shared-toolkit/PLAN.md, K4): while it is enabled, a pass runs at the
///     backend's first client, whenever the setting or the subscriptions change, and two seconds after the last change
///     in a connected folder's toolkit paths. One pass at a time; one asked while another runs follows it once. Each
///     pass is told to the clients (<see cref="Changed" />).
/// </summary>
internal sealed class ToolkitHost(
    AppState state,
    ISettingsService settings,
    ISubscriptionsService subscriptions,
    ToolkitFolders folders,
    ToolkitSync sync,
    TimeProvider time,
    ILogger<ToolkitHost> logger) : IDisposable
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

    private readonly Lock _gate = new();
    private readonly SemaphoreSlim _passes = new(1, 1);
    private ToolkitInfo _info = new();
    private bool _queued;
    private string? _signature;
    private bool _started;
    private ToolkitWatch? _watch;

    public void Dispose()
    {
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
        }

        _ = Task.Run(PruneBackups);
        state.Changed += (_, _) =>
        {
            if (Signature() != _signature) RequestPass();
        };
        Publish(Info with { Enabled = settings.Config.SharedToolkit });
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

    /// <summary>What a merge would do: the first one, or <paramref name="joining" /> joining the enabled toolkit.</summary>
    /// <exception cref="IOException">The toolkit's own files cannot be read.</exception>
    public ToolkitPreviewInfo Preview(string? joining, IReadOnlyDictionary<string, string>? choices)
    {
        var enabled = settings.Config.SharedToolkit;
        return ToolkitInfoMap.Preview(sync.Preview(folders.Connected(enabled ? joining : null), choices, !enabled));
    }

    /// <summary>The first merge, then the setting; nothing changes while a conflict has no choice.</summary>
    public async Task<ToolkitMergeResult> EnableAsync(IReadOnlyDictionary<string, string> choices)
    {
        await _passes.WaitAsync().ConfigureAwait(false);
        try
        {
            if (settings.Config.SharedToolkit) return new ToolkitMergeResult(true, Info.Conflicts) { Info = Info };

            sync.Clear();
            var connected = folders.Connected();
            var result = sync.Run(connected, choices, true);
            if (!result.Done)
            {
                sync.Clear();
                return new ToolkitMergeResult(false, ToolkitInfoMap.Conflicts(result.Conflicts));
            }

            settings.SetSharedToolkit(true);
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
            sync.Clear();
            _watch?.Watch([]);
            _signature = Signature();
            return Publish(new ToolkitInfo());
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
    ///     A subscription of this computer connected or taken off. Connected while the toolkit is enabled, its folder
    ///     joins it as a merge first; taken off, its marks are forgotten and its folder keeps what it holds.
    /// </summary>
    /// <exception cref="BackendException">A conflict of the joining folder has no choice.</exception>
    public async Task<AccountsChange> SetConnectedAsync(string id, bool connected, IReadOnlyDictionary<string, string>? choices)
    {
        if (!connected || !settings.Config.SharedToolkit)
        {
            var change = subscriptions.SetSharedToolkit(id, connected);
            if (change.IsOk && !connected) sync.Forget(ToolkitFolders.IdOf(id));
            return change;
        }

        await _passes.WaitAsync().ConfigureAwait(false);
        try
        {
            var joined = folders.Connected(id);
            var result = sync.Run(joined, choices, true);
            if (!result.Done)
                throw new BackendException(BackendErrorCode.InvalidArgument,
                    "The subscription's folder has entries that differ from the toolkit's: choose a variant for each first.");

            var change = subscriptions.SetSharedToolkit(id, true);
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
            Publish(new ToolkitInfo());
            return;
        }

        var connected = folders.Connected();
        Publish(Info with { Enabled = true, Busy = true });
        try
        {
            Passed(sync.Run(connected, choices), connected);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogError(error, "toolkit: the pass could not run");
            Publish(Info with { Busy = false, Error = error.Message });
        }
    }

    /// <summary>The watch follows the folders a pass took, and the clients learn what it did.</summary>
    private ToolkitInfo Passed(ToolkitPassResult result, IReadOnlyList<LocalToolkitFolder> connected)
    {
        _signature = Signature();
        _watch?.Watch(ToolkitFolders.Watched(connected));
        return Publish(ToolkitInfoMap.Of(true, result, connected.Select(folder => folder.Id).ToList(), time.GetUtcNow()));
    }

    private ToolkitInfo Publish(ToolkitInfo info)
    {
        lock (_gate)
        {
            _info = info;
        }

        Changed?.Invoke(this, info);
        return info;
    }

    /// <summary>What the passes depend on beside the folders' files: the setting and the connected subscriptions.</summary>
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
