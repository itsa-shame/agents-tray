using AgentsTray.Core.Services.Memory.Store;
using AgentsTray.Domain.Memory;
using AgentsTray.MachineHost.Errors;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Memory;

/// <summary>
///     The shared memory of a desktop's backend (docs/protocol/methods.md, Memory) over <see cref="MemoryHost" />; a
///     backend without it (a screenshot run) has none and refuses to enable it.
/// </summary>
internal sealed class MemoryApi(MemoryHost? host) : IMemoryApi
{
    public event EventHandler<MemoryInfo>? Changed
    {
        add
        {
            if (host is not null) host.Changed += value;
        }
        remove
        {
            if (host is not null) host.Changed -= value;
        }
    }

    /// <summary>The data folder's size is a walk of the folder: on the thread pool.</summary>
    public Task<MemoryInfo> InfoAsync(CancellationToken cancel = default)
    {
        return host is null
            ? Task.FromResult(new MemoryInfo(MemoryRelease.Version))
            : BackendErrors.OffThread(host.Measure, cancel);
    }

    public Task<MemoryInfo> SetEnabledAsync(bool enabled, CancellationToken cancel = default)
    {
        return host is null
            ? Task.FromException<MemoryInfo>(new BackendException(BackendErrorCode.Unsupported,
                "This backend keeps no shared memory."))
            : BackendErrors.Now(() => host.SetEnabled(enabled));
    }
}
