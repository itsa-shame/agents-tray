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
/// <param name="imports">The import of Claude Code's notes; null where there is no store.</param>
internal sealed class MemoryApi(MemoryHost? host, MemoryImports? imports = null) : IMemoryApi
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

    private static BackendException NoStore()
    {
        return new BackendException(BackendErrorCode.Unsupported, "This backend keeps no shared memory.");
    }
}
