using AgentsTray.Domain.Memory;

namespace AgentsTray.WinUI.Components.Memory.ViewModels;

/// <summary>
///     What the Memory page asks of the shell (AgentActions over the backend's <c>memory.*</c>). A refusal comes as a
///     <see cref="Protocol.BackendException" />, which the page words itself. UI thread.
/// </summary>
public interface IMemoryActions
{
    /// <summary>The shared memory's store as this computer has it (<c>memory.info</c>), with its data folder's size.</summary>
    Task<MemoryInfo> MemoryInfoAsync();

    /// <summary>
    ///     Shared memory enabled (the store is downloaded when it is not here, then started; the answer does not wait for
    ///     that) or disabled (<c>memory.setEnabled</c>).
    /// </summary>
    Task<MemoryInfo> SetMemoryEnabledAsync(bool enabled);

    /// <summary>What Claude Code's own memory here holds, by project and type (<c>memory.importPreview</c>).</summary>
    Task<IReadOnlyList<MemoryImportGroup>> MemoryImportPreviewAsync();

    /// <summary>The notes of the chosen groups written into the store (<c>memory.import</c>).</summary>
    Task<MemoryImportResult> ImportMemoryAsync(IReadOnlyCollection<MemoryImportChoice> choices);
}
