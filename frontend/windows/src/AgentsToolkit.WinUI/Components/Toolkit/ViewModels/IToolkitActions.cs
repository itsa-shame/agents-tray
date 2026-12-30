using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.WinUI.Components.Toolkit.ViewModels;

/// <summary>
///     What the Toolkit page and its sheet ask of the shell (AgentActions over the backend's <c>toolkit.*</c>). A
///     refusal comes as a <see cref="Protocol.BackendException" />, which the page words itself. UI thread.
/// </summary>
public interface IToolkitActions
{
    Task<ToolkitInfo> ToolkitInfoAsync();

    /// <summary>What a merge would do: the first one (no <paramref name="joining" />), or a subscription joining.</summary>
    Task<ToolkitPreviewInfo> ToolkitPreviewAsync(string? machineId, string? joining,
        IReadOnlyDictionary<string, string>? choices);

    Task<ToolkitMergeResult> EnableToolkitAsync(IReadOnlyDictionary<string, string> choices);

    Task<ToolkitInfo> DisableToolkitAsync();

    Task<ToolkitInfo> ResolveToolkitAsync(IReadOnlyDictionary<string, string> choices);

    /// <summary>A subscription connected (joining as a merge with the choices) or taken off; the error text, or null.</summary>
    Task<string?> SetSharedToolkitAsync(string? machineId, string id, bool connected,
        IReadOnlyDictionary<string, string>? choices = null);

    /// <summary>A page of the history (docs/toolkit-history/PLAN.md), the newest change first.</summary>
    /// <param name="before">The previous page's <c>Next</c>; null for the first.</param>
    /// <param name="key">Only the changes of this entry (<c>kind/name</c>).</param>
    Task<ToolkitHistoryPageInfo> ToolkitHistoryAsync(string? before, int limit, string? key = null);

    /// <summary>One change with each entry's diff.</summary>
    Task<ToolkitChangeInfo> ToolkitChangeAsync(string id);

    /// <summary>The entry's value after the change, back in every connected folder.</summary>
    Task<ToolkitInfo> RestoreToolkitAsync(string id, string key);

    /// <summary>The values before the change, back where nothing changed them since.</summary>
    Task<ToolkitUndoResult> UndoToolkitAsync(string id);

    Task<ToolkitInfo> ClearToolkitHistoryAsync();
}
