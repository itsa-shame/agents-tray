using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     The shared toolkit (docs/shared-toolkit/PLAN.md): Settings › Agents › Shared toolkit and its sheet over the
///     backend's <c>toolkit.*</c> and <c>subscriptions.setSharedToolkit</c>. A refusal goes back to the page, which
///     words it.
/// </summary>
public sealed partial class AgentActions
{
    public bool ToolkitEnabled => State.Config.SharedToolkit;

    public Task<ToolkitInfo> ToolkitInfoAsync()
    {
        return backend.Toolkit.InfoAsync();
    }

    public Task<ToolkitPreviewInfo> ToolkitPreviewAsync(string? machineId, string? joining,
        IReadOnlyDictionary<string, string>? choices)
    {
        return backend.Toolkit.MergePreviewAsync(machineId, joining, choices);
    }

    public Task<ToolkitMergeResult> EnableToolkitAsync(IReadOnlyDictionary<string, string> choices)
    {
        return backend.Toolkit.EnableAsync(choices);
    }

    public Task<ToolkitInfo> DisableToolkitAsync()
    {
        return backend.Toolkit.DisableAsync();
    }

    public Task<ToolkitInfo> ResolveToolkitAsync(IReadOnlyDictionary<string, string> choices)
    {
        return backend.Toolkit.ResolveAsync(choices);
    }

    public Task<ToolkitHistoryPageInfo> ToolkitHistoryAsync(string? before, int limit, string? key = null)
    {
        return backend.Toolkit.HistoryAsync(before, limit, key);
    }

    public Task<ToolkitChangeInfo> ToolkitChangeAsync(string id)
    {
        return backend.Toolkit.ChangeAsync(id);
    }

    public Task<ToolkitInfo> RestoreToolkitAsync(string id, string key)
    {
        return backend.Toolkit.RestoreAsync(id, key);
    }

    public Task<ToolkitUndoResult> UndoToolkitAsync(string id)
    {
        return backend.Toolkit.UndoAsync(id);
    }

    public Task<ToolkitInfo> ClearToolkitHistoryAsync()
    {
        return backend.Toolkit.ClearHistoryAsync();
    }

    public async Task<string?> SetSharedToolkitAsync(string? machineId, string id, bool connected,
        IReadOnlyDictionary<string, string>? choices = null)
    {
        try
        {
            var result = await backend.Subscriptions.SetSharedToolkitAsync(machineId ?? MachineIds.Local, id, connected,
                choices);
            return result.IsOk ? null : T.ErrorText(result.Error!.Value);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "accounts: could not change a subscription's shared toolkit switch");
            return $"{T.ActionError}: {error.Message}";
        }
    }
}
