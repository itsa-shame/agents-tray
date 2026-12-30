using AgentsToolkit.Core.Services.Memory.Browse;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.MachineHost.Errors;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;

namespace AgentsToolkit.Backend.Memory;

/// <summary>
///     The shared memory of a desktop's backend (docs/protocol/methods.md, Memory) over <see cref="MemoryHost" />; a
///     backend without it (a screenshot run) has none and refuses to enable it.
/// </summary>
/// <param name="imports">The import of the agents' own notes; null where there is no store.</param>
/// <param name="servers">The servers' part of the store; null where no server is followed.</param>
/// <param name="pages">The store's pages for the browser; null where there is no store.</param>
internal sealed class MemoryApi(
    MemoryHost? host,
    MemoryImports? imports = null,
    MemoryServers? servers = null,
    MemoryPages? pages = null) : IMemoryApi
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
                        pages?.Forget();
                    }).ConfigureAwait(false);
                }
                catch (MemoryException error)
                {
                    throw new BackendException(BackendErrorCode.Failed, error.Message);
                }
            });
    }

    public Task<IReadOnlyList<MemoryPageInfo>> PagesAsync(string? query, CancellationToken cancel = default)
    {
        return pages?.PagesAsync(query, cancel) ?? Task.FromException<IReadOnlyList<MemoryPageInfo>>(NoStore());
    }

    public Task<MemoryPageText> PageAsync(string workspace, string project, string path,
        CancellationToken cancel = default)
    {
        return pages?.PageAsync(new StorePath(workspace, project, path), cancel) ??
               Task.FromException<MemoryPageText>(NoStore());
    }

    public Task<IReadOnlyList<MemoryDiffLine>> PageDiffAsync(string workspace, string project, string path,
        string versionId, CancellationToken cancel = default)
    {
        return pages?.DiffAsync(new StorePath(workspace, project, path), versionId, cancel) ??
               Task.FromException<IReadOnlyList<MemoryDiffLine>>(NoStore());
    }

    public Task<MemorySaveOutcome> SavePageAsync(string workspace, string project, string path, string versionId,
        string body, CancellationToken cancel = default)
    {
        return pages?.SaveAsync(new StorePath(workspace, project, path), versionId, body, cancel) ??
               Task.FromException<MemorySaveOutcome>(NoStore());
    }

    private static BackendException NoStore()
    {
        return new BackendException(BackendErrorCode.Unsupported, "This backend keeps no shared memory.");
    }
}
