using AgentsTray.Domain.Toolkit;

namespace AgentsTray.WinUI.Components.Toolkit.ViewModels;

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
}
