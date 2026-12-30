using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Components.Memory.Helpers;
using AgentsToolkit.WinUI.Components.Memory.ViewModels;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     The shared memory (docs/shared-memory/PLAN.md): Settings › Agents › Memory reads the store's facts and switches
///     it over the backend's <c>memory.*</c>. A refusal goes back to the page, which words it.
/// </summary>
public sealed partial class AgentActions : IMemoryBrowserActions
{
    /// <summary>Opens the memory browser's window (the shell sets it).</summary>
    public Action OpenMemoryBrowserWindow { get; set; } = () => { };

    public void OpenMemoryBrowser()
    {
        OpenMemoryBrowserWindow();
    }

    public Task<IReadOnlyList<MemoryPageInfo>> MemoryPagesAsync(string query)
    {
        return backend.Memory.PagesAsync(query);
    }

    public Task<MemoryPageText> MemoryPageAsync(MemoryPageInfo page)
    {
        return backend.Memory.PageAsync(page.Workspace, page.Project, page.Path);
    }

    public Task<IReadOnlyList<MemoryDiffLine>> MemoryPageDiffAsync(MemoryPageInfo page, string versionId)
    {
        return backend.Memory.PageDiffAsync(page.Workspace, page.Project, page.Path, versionId);
    }

    public Task<MemorySaveOutcome> SaveMemoryPageAsync(MemoryPageInfo page, string versionId, string body)
    {
        return backend.Memory.SavePageAsync(page.Workspace, page.Project, page.Path, versionId, body);
    }

    public Task<bool> DropMemoryEditAsync()
    {
        return ConfirmAsync(T.MemoryDropTitle, T.MemoryDropText, T.MemoryDropAccept);
    }

    public string MemoryWriterName(MemoryWriter writer)
    {
        return MemoryWords.Writer(T, writer,
            id => State.Accounts.Accounts.FirstOrDefault(account => account.IsLocal && account.Id == id) is { } account
                ? T.AccountName(account)
                : null, id => NameOfMachine(id));
    }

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
