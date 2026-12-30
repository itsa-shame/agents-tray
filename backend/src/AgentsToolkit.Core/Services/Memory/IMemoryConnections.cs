using AgentsToolkit.Core.Services.Memory.Models;

namespace AgentsToolkit.Core.Services.Memory;

/// <summary>
///     The shared memory's entries in the folders of this computer's subscriptions (docs/shared-memory/PLAN.md,
///     decisions 4 and 5): a folder is connected while shared memory is enabled, the store's build is in place and the
///     subscription's own switch is on.
/// </summary>
public interface IMemoryConnections
{
    /// <summary>
    ///     Brings every subscription's folder to what the settings say now. A folder that fails is logged and reported,
    ///     the others go on; nothing is thrown.
    /// </summary>
    IReadOnlyList<MemoryConnectionResult> Reconcile();

    /// <summary>
    ///     From now on the folders follow the settings and the subscriptions: a change of the switch, of a subscription's
    ///     own switch, or a subscription added or removed reconciles them off the caller's thread. Once is enough.
    /// </summary>
    void Watch();
}
