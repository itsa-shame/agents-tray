using AgentsTray.Domain.Memory;

namespace AgentsTray.Protocol.Api;

/// <summary>
///     The shared memory (docs/shared-memory/PLAN.md): one store on this computer for every connected subscription,
///     downloaded when it is first enabled and run by the backend while it is enabled. Which subscriptions are connected
///     is the subscriptions' own setting.
/// </summary>
public interface IMemoryApi
{
    /// <summary>The store's state changed (<c>memory.changed</c>): a download's progress, a start, a stop, a failure.</summary>
    event EventHandler<MemoryInfo>? Changed;

    /// <summary>The store as it stands, with its data folder's size; nothing is started or changed.</summary>
    Task<MemoryInfo> InfoAsync(CancellationToken cancel = default);

    /// <summary>
    ///     Enables shared memory (the store is downloaded when it is not here yet, then started; the answer does not wait
    ///     for that, <see cref="Changed" /> follows it) or disables it (the store is stopped; its data stays).
    /// </summary>
    Task<MemoryInfo> SetEnabledAsync(bool enabled, CancellationToken cancel = default);

    /// <summary>
    ///     Removes everything the store holds (<c>memory.clear</c>): every page with its history, the sessions and
    ///     the observations of every agent and project, the servers' keys (each connected server gets a new one)
    ///     and the record of what was imported. The store is stopped for it and started again when shared memory is
    ///     enabled; the answer comes once that is done. The agents' own files are not touched. Refused where the
    ///     store is not installed.
    /// </summary>
    Task<MemoryInfo> ClearAsync(CancellationToken cancel = default);

    /// <summary>
    ///     What the agents' own memory on this computer holds that can be imported (<c>memory.importPreview</c>): the
    ///     notes of every Claude subscription's folder, by the shared memory's project and Claude Code's type, with how
    ///     many are new since the last import. Nothing is written. Needs the store running.
    /// </summary>
    Task<IReadOnlyList<MemoryImportGroup>> ImportPreviewAsync(CancellationToken cancel = default);

    /// <summary>
    ///     Writes the notes of the chosen groups into the store as pages (<c>memory.import</c>); a note that is the same
    ///     since its last import is left alone, so a second import changes nothing. The note files are only read.
    /// </summary>
    Task<MemoryImportResult> ImportAsync(IReadOnlyCollection<MemoryImportChoice> choices,
        CancellationToken cancel = default);
}
