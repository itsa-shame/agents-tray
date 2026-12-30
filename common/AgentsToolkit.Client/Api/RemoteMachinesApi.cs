using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Client.Api;

internal sealed class RemoteMachinesApi(RemoteBackend backend) : IMachinesApi
{
    /// <summary>Raised on the connection's reading thread.</summary>
    public event EventHandler<MachineProgress>? Progress;

    /// <summary>Raised on the connection's reading thread.</summary>
    public event EventHandler<MachinesChange>? Changed;

    public Task<IReadOnlyList<Machine>> ListAsync(CancellationToken cancel = default)
    {
        return backend.CallAsync<IReadOnlyList<Machine>>(BackendProtocol.MachinesList, null, cancel);
    }

    public Task<HostKeyOffer> HostKeyAsync(string address, int port, CancellationToken cancel = default)
    {
        return backend.CallAsync<HostKeyOffer>(BackendProtocol.MachinesHostKey,
            RpcArgs.Of("address", address, "port", port), cancel);
    }

    public Task<HostKeyOffer> TrustHostKeyAsync(string address, int port, string fingerprint,
        CancellationToken cancel = default)
    {
        return backend.CallAsync<HostKeyOffer>(BackendProtocol.MachinesTrustHostKey,
            RpcArgs.Of("address", address, "port", port, "fingerprint", fingerprint), cancel);
    }

    public Task<IReadOnlyList<PublicKeyFile>> PublicKeysAsync(CancellationToken cancel = default)
    {
        return backend.CallAsync<IReadOnlyList<PublicKeyFile>>(BackendProtocol.MachinesPublicKeys, null, cancel);
    }

    public Task<PublicKeyFile> CreateKeyAsync(CancellationToken cancel = default)
    {
        return backend.CallAsync<PublicKeyFile>(BackendProtocol.MachinesCreateKey, null, cancel);
    }

    public Task<MachineProbe> ProbeAsync(SetupLogin login, CancellationToken cancel = default)
    {
        return backend.CallAsync<MachineProbe>(BackendProtocol.MachinesProbe, RpcArgs.Of("login", login), cancel);
    }

    public Task<MachineRunOutcome> SetUpAsync(string run, string session, SetupRequest request,
        CancellationToken cancel = default)
    {
        return backend.CallAsync<MachineRunOutcome>(BackendProtocol.MachinesSetUp,
            RpcArgs.Of("run", run, "session", session, "request", request), cancel);
    }

    public Task<MachineRunOutcome> UpdateAsync(string run, string machineId, CancellationToken cancel = default)
    {
        return backend.CallAsync<MachineRunOutcome>(BackendProtocol.MachinesUpdate,
            RpcArgs.Of("run", run, "machineId", machineId), cancel);
    }

    public Task<MachineRunOutcome> CleanAsync(string run, string? machineId, string? session, CleanData data,
        CancellationToken cancel = default)
    {
        return backend.CallAsync<MachineRunOutcome>(BackendProtocol.MachinesClean,
            RpcArgs.Of("run", run, "machineId", machineId, "session", session, "data", data), cancel);
    }

    public Task RemoveAsync(string machineId, CancellationToken cancel = default)
    {
        return backend.CallAsync(BackendProtocol.MachinesRemove, RpcArgs.Of("machineId", machineId), cancel);
    }

    public Task<Machine> RenameAsync(string machineId, string name, CancellationToken cancel = default)
    {
        return backend.CallAsync<Machine>(BackendProtocol.MachinesRename,
            RpcArgs.Of("machineId", machineId, "name", name), cancel);
    }

    public Task<bool> CancelAsync(string run, CancellationToken cancel = default)
    {
        return backend.CallAsync<bool>(BackendProtocol.MachinesCancel, RpcArgs.Of("run", run), cancel);
    }

    public Task EndSessionAsync(string session, CancellationToken cancel = default)
    {
        return backend.CallAsync(BackendProtocol.MachinesEndSession, RpcArgs.Of("session", session), cancel);
    }

    internal void OnProgress(MachineProgress progress)
    {
        Progress?.Invoke(this, progress);
    }

    internal void OnChanged(MachinesChange change)
    {
        Changed?.Invoke(this, change);
    }
}
