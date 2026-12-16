using AgentsTray.Core.Services.Memory.Models;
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
/// <param name="imports">The import of the agents' own notes; null where there is no store.</param>
/// <param name="servers">The servers' part of the store; null where no server is followed.</param>
internal sealed class MemoryApi(MemoryHost? host, MemoryImports? imports = null, MemoryServers? servers = null)
    : IMemoryApi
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

    /// <summary>Reads the notes and asks the store's program for the projects' names: on the thread pool.</summary>
    public Task<IReadOnlyList<MemoryImportGroup>> ImportPreviewAsync(CancellationToken cancel = default)
    {
        return imports is null
            ? Task.FromException<IReadOnlyList<MemoryImportGroup>>(NoStore())
            : BackendErrors.OffThread(imports.Preview, cancel);
    }

    public Task<MemoryImportResult> ImportAsync(IReadOnlyCollection<MemoryImportChoice> choices,
        CancellationToken cancel = default)
    {
        return imports is null
            ? Task.FromException<MemoryImportResult>(NoStore())
            : BackendErrors.OffThread(() => imports.Run(choices), cancel);
    }

    public Task<MemoryInfo> ClearAsync(CancellationToken cancel = default)
    {
        return host is null
            ? Task.FromException<MemoryInfo>(NoStore())
            : BackendErrors.RunAsync(async () =>
            {
                try
                {
                    return await host.ClearAsync(() =>
                    {
                        imports?.Forget();
                        servers?.ForgetKeys();
                    }).ConfigureAwait(false);
                }
                catch (MemoryException error)
                {
                    throw new BackendException(BackendErrorCode.Failed, error.Message);
                }
            });
    }

    private static BackendException NoStore()
    {
        return new BackendException(BackendErrorCode.Unsupported, "This backend keeps no shared memory.");
    }
}
