using AgentsTray.Domain.Toolkit;

namespace AgentsTray.Protocol.Api;

/// <summary>
///     The shared toolkit (docs/shared-toolkit/PLAN.md): one set of skills, rules, agents and MCP servers kept in step
///     across the connected subscriptions while it is enabled. Which subscriptions are connected is the subscriptions'
///     own setting (<c>subscriptions.setSharedToolkit</c>). A choice settles a conflict by its id: the variant's id.
/// </summary>
public interface IToolkitApi
{
    /// <summary>The toolkit changed (<c>toolkit.changed</c>): a pass began or ended, a setting changed.</summary>
    event EventHandler<ToolkitInfo>? Changed;

    Task<ToolkitInfo> InfoAsync(CancellationToken cancel = default);

    /// <summary>
    ///     What a merge would do (<c>toolkit.mergePreview</c>), nothing written: the first one while the toolkit is
    ///     disabled, of every connected subscription; while it is enabled, a subscription not yet connected joining it.
    /// </summary>
    /// <param name="machineId">The joining subscription's machine; null for this computer.</param>
    /// <param name="joining">The joining subscription; null for the first merge.</param>
    /// <param name="choices">Variants already chosen, by conflict id: their conflicts are settled in the preview.</param>
    Task<ToolkitPreviewInfo> MergePreviewAsync(string? machineId, string? joining,
        IReadOnlyDictionary<string, string>? choices, CancellationToken cancel = default);

    /// <summary>
    ///     Enables the toolkit with its first merge (<c>toolkit.enable</c>); while a conflict has no choice nothing is
    ///     written, the toolkit stays disabled and the answer lists the conflicts.
    /// </summary>
    Task<ToolkitMergeResult> EnableAsync(IReadOnlyDictionary<string, string> choices, CancellationToken cancel = default);

    /// <summary>Disables the toolkit (<c>toolkit.disable</c>): every folder keeps what it holds.</summary>
    Task<ToolkitInfo> DisableAsync(CancellationToken cancel = default);

    /// <summary>Settles conflicts with the chosen variants, then a pass writes them (<c>toolkit.resolve</c>).</summary>
    Task<ToolkitInfo> ResolveAsync(IReadOnlyDictionary<string, string> choices, CancellationToken cancel = default);
}
