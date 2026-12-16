using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Memory;
using AgentsTray.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsTray.WinUI.Common.Shell;

/// <summary>
///     The shared memory (docs/shared-memory/PLAN.md): Settings › Agents › Memory reads the store's facts and switches
///     it over the backend's <c>memory.*</c>. A refusal goes back to the page, which words it.
/// </summary>
public sealed partial class AgentActions
{
    public Task<MemoryInfo> MemoryInfoAsync()
    {
        return backend.Memory.InfoAsync();
    }

    public Task<MemoryInfo> SetMemoryEnabledAsync(bool enabled)
    {
        return backend.Memory.SetEnabledAsync(enabled);
    }

    public async Task<MemoryInfo?> CleanMemoryAsync()
    {
        if (!await ConfirmAsync(T.MemoryCleanTitle, T.MemoryCleanText, T.MemoryCleanAccept)) return null;

        return await backend.Memory.ClearAsync();
    }

    public Task<IReadOnlyList<MemoryImportGroup>> MemoryImportPreviewAsync()
    {
        return backend.Memory.ImportPreviewAsync();
    }

    public Task<MemoryImportResult> ImportMemoryAsync(IReadOnlyCollection<MemoryImportChoice> choices)
    {
        return backend.Memory.ImportAsync(choices);
    }

    /// <summary>A subscription's own switch; the error text, or null when it is as asked.</summary>
    public async Task<string?> SetSharedMemoryAsync(string? machineId, string id, bool connected)
    {
        try
        {
            var result = await backend.Subscriptions.SetSharedMemoryAsync(machineId ?? MachineIds.Local, id, connected);
            return result.IsOk ? null : T.ErrorText(result.Error!.Value);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "accounts: could not change a subscription's shared memory switch");
            return $"{T.ActionError}: {error.Message}";
        }
    }
}
