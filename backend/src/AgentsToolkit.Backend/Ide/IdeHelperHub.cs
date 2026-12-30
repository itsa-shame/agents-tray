using System.Collections.Immutable;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Ide;

/// <summary>
///     The IDE helpers attached to the backend (docs/protocol/ide-helpers.md): their IDE, folders and the launches they run;
///     the launches waiting for a helper. A launch goes (<see cref="IdeProtocol.Open" />) to an attached helper of its IDE
///     that has its folder open, at once or when one attaches or reports the folder; one no helper opened within
///     <paramref name="pickUpTime" /> is dropped (<see cref="Dropped" />). Focus and close go to the helper that runs it.
/// </summary>
/// <param name="os">How folders compare: case aside on Windows and macOS.</param>
public sealed class IdeHelperHub(HostOs os, TimeSpan pickUpTime, ILogger<IdeHelperHub> logger) : IIdeHelpers
{
    private readonly Dictionary<RpcConnection, Helper> _helpers = new();
    private readonly Lock _gate = new();
    private readonly Dictionary<string, Waiting> _waiting = new(StringComparer.Ordinal);
    private ImmutableHashSet<string> _restarts = ImmutableHashSet<string>.Empty;

    public event Action<IdeRequest>? Dropped;

    public void Launch(IdeRequest launch)
    {
        var expiry = new CancellationTokenSource();
        lock (_gate)
        {
            _waiting[launch.Id] = new Waiting(launch, expiry);
        }

        _ = ExpireAsync(launch.Id, expiry.Token);
        Dispatch();
    }

    public void AwaitRestart(string app)
    {
        lock (_gate)
        {
            _restarts = _restarts.Add(app);
        }

        logger.LogInformation("ide: {App} loads its new helper at its next start", app);
    }

    public bool AwaitsRestart(string app)
    {
        lock (_gate)
        {
            return _restarts.Contains(app) && _helpers.Values.All(helper => helper.App != app);
        }
    }

    public bool HasFolder(string app, string folder)
    {
        lock (_gate)
        {
            return _helpers.Values.Any(helper => helper.App == app && helper.Folders.Contains(Folder(folder)));
        }
    }

    public void Cancel(string launchId)
    {
        lock (_gate)
        {
            if (_waiting.Remove(launchId, out var waiting)) waiting.Expiry.Cancel();
        }
    }

    public async Task<bool> FocusAsync(string launchId, CancellationToken cancel = default)
    {
        if (OwnerOf(launchId) is not { } owner) return false;

        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            timeout.CancelAfter(IdeProtocol.FocusTimeout);
            var result = await owner.CallAsync<IdeFocusResult>(IdeProtocol.Focus, RpcArgs.Of("launch", launchId),
                timeout.Token).ConfigureAwait(false);
            return result.Shown;
        }
        catch (Exception error) when (error is BackendException or OperationCanceledException)
        {
            logger.LogWarning("ide: the helper did not show launch {Id}: {Message}", launchId, error.Message);
            return false;
        }
    }

    public async Task<bool> CloseAsync(string launchId, CancellationToken cancel = default)
    {
        if (OwnerOf(launchId) is not { } owner) return false;

        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            timeout.CancelAfter(IdeProtocol.CloseTimeout);
            var result = await owner.CallAsync<IdeCloseResult>(IdeProtocol.Close, RpcArgs.Of("launch", launchId),
                timeout.Token).ConfigureAwait(false);
            return result.Closing;
        }
        catch (Exception error) when (error is BackendException or OperationCanceledException)
        {
            // Closing a VS Code window ends its connection, which may beat the answer.
            logger.LogWarning("ide: the helper did not answer the close of launch {Id}: {Message}", launchId,
                error.Message);
            return false;
        }
    }

    /// <summary>The connection becomes an IDE helper's (<see cref="IdeProtocol.Attach" />); a contract it does not speak is refused.</summary>
    /// <exception cref="BackendException"><see cref="BackendErrorCode.InvalidArgument" />: another contract.</exception>
    public IdeWelcome Attach(RpcConnection connection, IdeAttach attach)
    {
        if (attach.Protocol != IdeProtocol.Version)
            throw new BackendException(BackendErrorCode.InvalidArgument,
                $"The backend speaks IDE protocol {IdeProtocol.Version}, not {attach.Protocol}.");

        lock (_gate)
        {
            _helpers[connection] = new Helper(attach.App, attach.Pid, attach.Plugin, Folders(attach.Folders),
                attach.Launches.Where(IdeRequest.IsId).ToHashSet(StringComparer.Ordinal));
            _restarts = _restarts.Remove(attach.App);
        }

        logger.LogInformation("ide: {App} {Ide} attached (pid {Pid}, plugin {Plugin}, {Folders} folders, {Launches} launches)",
            attach.App, attach.Ide, attach.Pid, attach.Plugin, attach.Folders.Count, attach.Launches.Count);
        Dispatch();
        return new IdeWelcome(IdeProtocol.Version, Environment.ProcessId, BackendBuild.Current);
    }

    /// <summary>A helper's folders again (<see cref="IdeProtocol.Folders" />): a waiting launch may go to it now.</summary>
    public void Folders(RpcConnection connection, IdeFolders folders)
    {
        lock (_gate)
        {
            if (!_helpers.TryGetValue(connection, out var helper)) return;

            _helpers[connection] = helper with { Folders = Folders(folders.Folders) };
        }

        Dispatch();
    }

    /// <summary>A launch's tab closed (<see cref="IdeProtocol.TabClosed" />): its helper runs it no more.</summary>
    public void TabClosed(RpcConnection connection, string launchId)
    {
        lock (_gate)
        {
            if (_helpers.TryGetValue(connection, out var helper)) helper.Launches.Remove(launchId);
        }
    }

    /// <summary>The connection closed; true when it was a helper's (its launches have no helper any more).</summary>
    public bool Detach(RpcConnection connection)
    {
        Helper? helper;
        lock (_gate)
        {
            if (!_helpers.Remove(connection, out helper)) return false;
        }

        logger.LogInformation("ide: {App} (pid {Pid}) detached", helper.App, helper.Pid);
        return true;
    }

    /// <summary>The attached helpers' IDEs and plugin versions, for the log and the settings.</summary>
    public IReadOnlyList<(string App, string Plugin)> Attached()
    {
        lock (_gate)
        {
            return _helpers.Values.Select(helper => (helper.App, helper.Plugin)).ToList();
        }
    }

    /// <summary>Every waiting launch that an attached helper can open goes to it (one helper at a time per launch).</summary>
    private void Dispatch()
    {
        List<(Waiting Launch, RpcConnection Helper)> sends = [];
        lock (_gate)
        {
            foreach (var waiting in _waiting.Values.Where(waiting => !waiting.Sending))
            {
                var target = _helpers.FirstOrDefault(pair => pair.Value.App == waiting.Launch.App &&
                                                             pair.Value.Folders.Contains(Folder(waiting.Launch.Folder)));
                if (target.Key is null) continue;

                waiting.Sending = true;
                sends.Add((waiting, target.Key));
            }
        }

        foreach (var (waiting, helper) in sends) _ = OpenAsync(waiting, helper);
    }

    private async Task OpenAsync(Waiting waiting, RpcConnection connection)
    {
        var launch = waiting.Launch;
        IdeOpenResult result;
        try
        {
            using var timeout = new CancellationTokenSource(IdeProtocol.OpenTimeout);
            result = await connection.CallAsync<IdeOpenResult>(IdeProtocol.Open,
                new IdeOpen(launch.Id, launch.Folder, launch.Title, launch.Command), timeout.Token).ConfigureAwait(false);
        }
        catch (Exception error) when (error is BackendException or OperationCanceledException)
        {
            result = new IdeOpenResult(false, IdeProtocol.FolderNotOpen, error.Message);
        }

        if (result.Opened)
        {
            lock (_gate)
            {
                _waiting.Remove(launch.Id);
                if (_helpers.TryGetValue(connection, out var helper)) helper.Launches.Add(launch.Id);
            }

            waiting.Expiry.Cancel();
            logger.LogInformation("ide: launch {Id} opened in {App}", launch.Id, launch.App);
            return;
        }

        if (result.Reason == IdeProtocol.FolderNotOpen)
        {
            // Another helper (or a later ide.folders) may still open it.
            logger.LogInformation("ide: launch {Id} not opened by that helper ({Message}); it waits", launch.Id,
                result.Message ?? result.Reason);
            lock (_gate)
            {
                waiting.Sending = false;
            }

            return;
        }

        logger.LogWarning("ide: {App} did not open launch {Id}: {Reason} {Message}", launch.App, launch.Id, result.Reason,
            result.Message);
        Drop(launch.Id);
    }

    private async Task ExpireAsync(string launchId, CancellationToken cancel)
    {
        try
        {
            await Task.Delay(pickUpTime, cancel).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        string why;
        lock (_gate)
        {
            if (!_waiting.TryGetValue(launchId, out var waiting)) return;

            var app = waiting.Launch.App;
            why = _helpers.Values.Any(helper => helper.App == app)
                ? "no attached helper had its folder open"
                : "no helper of that IDE attached";
        }

        logger.LogWarning("ide: launch {Id} dropped: {Why}", launchId, why);
        Drop(launchId);
    }

    private void Drop(string launchId)
    {
        Waiting? waiting;
        lock (_gate)
        {
            if (!_waiting.Remove(launchId, out waiting)) return;
        }

        waiting.Expiry.Cancel();
        Dropped?.Invoke(waiting.Launch);
    }

    private RpcConnection? OwnerOf(string launchId)
    {
        lock (_gate)
        {
            return _helpers.FirstOrDefault(pair => pair.Value.Launches.Contains(launchId)).Key;
        }
    }

    private HashSet<string> Folders(IEnumerable<string> folders)
    {
        return folders.Select(Folder).ToHashSet(os == HostOs.Linux ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     A folder as helpers and launches are compared: no trailing separator, on Windows backslashes only, links
    ///     resolved (<see cref="FolderLinks" />).
    /// </summary>
    private string Folder(string folder)
    {
        var plain = os == HostOs.Windows ? folder.Replace('/', '\\') : folder;
        var trimmed = plain.TrimEnd('\\', '/');
        // A root keeps its separator: C:\, /.
        return FolderLinks.Resolve(trimmed.Length == 0 || trimmed.EndsWith(':') ? plain : trimmed);
    }

    private sealed record Helper(string App, int Pid, string Plugin, HashSet<string> Folders, HashSet<string> Launches);

    private sealed class Waiting(IdeRequest launch, CancellationTokenSource expiry)
    {
        public IdeRequest Launch { get; } = launch;

        public CancellationTokenSource Expiry { get; } = expiry;

        /// <summary>An ide.open of it is in flight (guarded by the hub's lock).</summary>
        public bool Sending { get; set; }
    }
}
