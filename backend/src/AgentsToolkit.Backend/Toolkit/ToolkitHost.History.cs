using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Toolkit;

/// <summary>
///     The toolkit's history through the host (docs/toolkit-history/PLAN.md): reading it, and putting values back,
///     which runs a pass and tells the clients as every pass does.
/// </summary>
internal sealed partial class ToolkitHost
{
    /// <summary>The most records one page carries.</summary>
    public const int MaxHistoryPage = 200;

    /// <exception cref="BackendException">The limit or the key is not valid.</exception>
    public ToolkitHistoryPageInfo History(string? before, int limit, string? key)
    {
        if (limit is < 1 or > MaxHistoryPage)
            throw new BackendException(BackendErrorCode.InvalidArgument, $"The limit must be 1 to {MaxHistoryPage}.");

        return ToolkitHistoryMap.Page(sync.History(before, limit, key is null ? null : KeyOf(key)));
    }

    /// <exception cref="BackendException">The history has no such change.</exception>
    public ToolkitChangeInfo Change(string id)
    {
        return sync.Change(id) is { } detail
            ? ToolkitHistoryMap.Change(detail)
            : throw new BackendException(BackendErrorCode.InvalidArgument, $"The history has no change {id}.");
    }

    /// <exception cref="BackendException">The toolkit is off, or the change or its entry is not in the history.</exception>
    public async Task<ToolkitInfo> RestoreAsync(string id, string key)
    {
        var entry = KeyOf(key);
        await _passes.WaitAsync().ConfigureAwait(false);
        try
        {
            RequireOn();
            var connected = All();
            var result = Refused(() => sync.Restore(connected, id, entry));
            return Passed(result.Pass, connected);
        }
        finally
        {
            _passes.Release();
        }
    }

    /// <exception cref="BackendException">The toolkit is off, or the record is no change that can be undone.</exception>
    public async Task<ToolkitUndoResult> UndoAsync(string id)
    {
        await _passes.WaitAsync().ConfigureAwait(false);
        try
        {
            RequireOn();
            var connected = All();
            var result = Refused(() => sync.Undo(connected, id));
            return new ToolkitUndoResult(Passed(result.Pass, connected))
            {
                Left = result.Left.Select(left => left.ToString()).ToList()
            };
        }
        finally
        {
            _passes.Release();
        }
    }

    public async Task<ToolkitInfo> ClearHistoryAsync()
    {
        await _passes.WaitAsync().ConfigureAwait(false);
        try
        {
            sync.ClearHistory();
            return Publish(Info with { LastChange = LastChange() });
        }
        finally
        {
            _passes.Release();
        }
    }

    /// <summary>The newest change's id; null without one, or when the history cannot be read (logged).</summary>
    private string? LastChange()
    {
        try
        {
            return sync.History(null, 1).Records.FirstOrDefault()?.Id;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(error, "toolkit: the history could not be read");
            return null;
        }
    }

    /// <summary>Old records go, and a history that has none starts from the set (T4, T10).</summary>
    private void KeepHistory()
    {
        try
        {
            var removed = sync.PruneHistory();
            if (removed > 0) logger.LogInformation("toolkit: removed {Count} history records older than 30 days", removed);
            sync.StartHistory();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(error, "toolkit: the history could not be pruned");
        }
    }

    private void RequireOn()
    {
        if (!settings.Config.SharedToolkit)
            throw new BackendException(BackendErrorCode.InvalidArgument, "The shared toolkit is off: nothing can be put back.");
    }

    private static ToolkitKey KeyOf(string text)
    {
        try
        {
            return ToolkitKey.Parse(text);
        }
        catch (FormatException error)
        {
            throw new BackendException(BackendErrorCode.InvalidArgument, error.Message, error);
        }
    }

    /// <summary>Core's refusals of a restore or an undo as the API reports them.</summary>
    private static T Refused<T>(Func<T> call)
    {
        try
        {
            return call();
        }
        catch (Exception error) when (error is KeyNotFoundException or InvalidOperationException)
        {
            throw new BackendException(BackendErrorCode.InvalidArgument, error.Message, error);
        }
    }
}
