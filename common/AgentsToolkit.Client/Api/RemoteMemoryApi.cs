using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Client.Api;

internal sealed class RemoteMemoryApi(RemoteBackend backend) : IMemoryApi
{
    /// <summary>Raised on the connection's reading thread.</summary>
    public event EventHandler<MemoryInfo>? Changed;

    public Task<MemoryInfo> InfoAsync(CancellationToken cancel = default)
    {
        return backend.CallAsync<MemoryInfo>(BackendProtocol.MemoryInfo, null, cancel);
    }

    public Task<MemoryInfo> SetEnabledAsync(bool enabled, CancellationToken cancel = default)
    {
        return backend.CallAsync<MemoryInfo>(BackendProtocol.MemorySetEnabled, RpcArgs.Of("enabled", enabled), cancel);
    }

    public Task<MemoryInfo> ClearAsync(CancellationToken cancel = default)
    {
        return backend.CallAsync<MemoryInfo>(BackendProtocol.MemoryClear, null, cancel);
    }

    public Task<IReadOnlyList<MemoryImportGroup>> ImportPreviewAsync(CancellationToken cancel = default)
    {
        return backend.CallAsync<IReadOnlyList<MemoryImportGroup>>(BackendProtocol.MemoryImportPreview, null, cancel);
    }

    public Task<MemoryImportResult> ImportAsync(IReadOnlyCollection<MemoryImportChoice> choices,
        CancellationToken cancel = default)
    {
        return backend.CallAsync<MemoryImportResult>(BackendProtocol.MemoryImport, RpcArgs.Of("choices", choices), cancel);
    }

    public Task<IReadOnlyList<MemoryPageInfo>> PagesAsync(string? query, CancellationToken cancel = default)
    {
        return backend.CallAsync<IReadOnlyList<MemoryPageInfo>>(BackendProtocol.MemoryPages, RpcArgs.Of("query", query),
            cancel);
    }

    public Task<MemoryPageText> PageAsync(string workspace, string project, string path,
        CancellationToken cancel = default)
    {
        return backend.CallAsync<MemoryPageText>(BackendProtocol.MemoryPage,
            RpcArgs.Of("workspace", workspace, "project", project, "path", path), cancel);
    }

    public Task<IReadOnlyList<MemoryDiffLine>> PageDiffAsync(string workspace, string project, string path,
        string versionId, CancellationToken cancel = default)
    {
        return backend.CallAsync<IReadOnlyList<MemoryDiffLine>>(BackendProtocol.MemoryPageDiff,
            RpcArgs.Of("workspace", workspace, "project", project, "path", path, "versionId", versionId), cancel);
    }

    public Task<MemorySaveOutcome> SavePageAsync(string workspace, string project, string path, string versionId,
        string body, CancellationToken cancel = default)
    {
        return backend.CallAsync<MemorySaveOutcome>(BackendProtocol.MemorySavePage,
            RpcArgs.Of("workspace", workspace, "project", project, "path", path, "versionId", versionId, "body", body),
            cancel);
    }

    internal void OnChanged(MemoryInfo info)
    {
        Changed?.Invoke(this, info);
    }
}
