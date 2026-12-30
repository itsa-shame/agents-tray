using AgentsToolkit.MachineHost.Errors;
using AgentsToolkit.Core.Services.ServerSetup;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;

namespace AgentsToolkit.Backend.Machines;

/// <summary>
///     The machines API: this computer, by its local name, then the servers the settings store with how each link stands
///     (<see cref="MachineLinks" />: <c>machines.changed</c> also when that changes); and adding, updating and cleaning a
///     server through the setup service (docs/remote-agents/PLAN.md, R3); an update wakes the server's link. Reading keys and host keys runs
///     off the caller's thread; a run returns when it ended (its steps come as <see cref="Progress" /> meanwhile) and
///     does not end with the connection that asked: <c>machines.cancel</c> ends it. A server's backend and a screenshot
///     run set no server up (<see cref="BackendErrorCode.Unsupported" />).
/// </summary>
public sealed class MachinesApi : IMachinesApi
{
    public event EventHandler<MachineProgress>? Progress;

    public event EventHandler<MachinesChange>? Changed;

    private readonly MachineLinks? _links;
    private readonly string _localName;
    private readonly Func<StoredMachines> _machines;
    private readonly Func<string, MachineMemory?>? _memory;
    private readonly IServerSetupService? _setup;

    /// <param name="setup">The setup service; null where servers are not set up (a server's backend, a screenshot run).</param>
    /// <param name="watch">Tells when the stored servers changed; null where they never do.</param>
    /// <param name="links">The servers' links; null where there are none.</param>
    /// <param name="memory">A server's part of the shared memory as it last answered, by its id; null where none is followed.</param>
    public MachinesApi(string localName, Func<StoredMachines> machines, IServerSetupService? setup, MachinesWatch? watch,
        MachineLinks? links = null, Func<string, MachineMemory?>? memory = null)
    {
        _localName = localName;
        _machines = machines;
        _setup = setup;
        _links = links;
        _memory = memory;
        if (setup is not null) setup.Progress += (_, progress) => Progress?.Invoke(this, progress);
        if (watch is not null) watch.Changed += (_, _) => Changed?.Invoke(this, new MachinesChange(List()));
        if (links is not null) links.StateChanged += (_, _) => Changed?.Invoke(this, new MachinesChange(List()));
    }

    public Task<IReadOnlyList<Machine>> ListAsync(CancellationToken cancel = default)
    {
        return Task.FromResult(List());
    }

    /// <summary>This computer, then the stored servers, each with its link's state (none before the first client).</summary>
    public IReadOnlyList<Machine> List()
    {
        return
        [
            Machine.Local(_localName),
            .. _machines().Items.Select(server => server with
            {
                Connection = _links?.Find(server.Id)?.State, Memory = _memory?.Invoke(server.Id)
            })
        ];
    }

    /// <summary>Something outside the stored servers and their links changed what the list says (a server's memory part).</summary>
    public void Tell()
    {
        Changed?.Invoke(this, new MachinesChange(List()));
    }

    public Task<HostKeyOffer> HostKeyAsync(string address, int port, CancellationToken cancel = default)
    {
        return WithSetup(setup => BackendErrors.OffThread(() => setup.HostKey(address, port), cancel));
    }

    public Task<HostKeyOffer> TrustHostKeyAsync(string address, int port, string fingerprint,
        CancellationToken cancel = default)
    {
        return WithSetup(setup => BackendErrors.OffThread(() => setup.TrustHostKey(address, port, fingerprint), cancel));
    }

    public Task<IReadOnlyList<PublicKeyFile>> PublicKeysAsync(CancellationToken cancel = default)
    {
        return WithSetup(setup => BackendErrors.OffThread(setup.PublicKeys, cancel));
    }

    public Task<PublicKeyFile> CreateKeyAsync(CancellationToken cancel = default)
    {
        return WithSetup(setup => BackendErrors.OffThread(setup.CreateKey, cancel));
    }

    public Task<MachineProbe> ProbeAsync(SetupLogin login, CancellationToken cancel = default)
    {
        return WithSetup(setup => BackendErrors.RunAsync(() => Task.Run(() => setup.ProbeAsync(login, cancel), cancel)));
    }

    /// <remarks>The connection's own cancellation is not the run's: a run ends by <c>machines.cancel</c>.</remarks>
    public Task<MachineRunOutcome> SetUpAsync(string run, string session, SetupRequest request,
        CancellationToken cancel = default)
    {
        return WithSetup(setup => BackendErrors.RunAsync(() => setup.SetUpAsync(run, session, request)));
    }

    public Task<MachineRunOutcome> UpdateAsync(string run, string machineId, CancellationToken cancel = default)
    {
        return WithSetup(setup => BackendErrors.RunAsync(async () =>
        {
            var outcome = await setup.UpdateAsync(run, machineId).ConfigureAwait(false);
            if (outcome.Failure is null) _links?.Find(machineId)?.Wake();
            return outcome;
        }));
    }

    public Task<MachineRunOutcome> CleanAsync(string run, string? machineId, string? session, CleanData data,
        CancellationToken cancel = default)
    {
        return WithSetup(setup => BackendErrors.RunAsync(() => setup.CleanAsync(run, machineId, session, data)));
    }

    public Task RemoveAsync(string machineId, CancellationToken cancel = default)
    {
        return WithSetup(setup => BackendErrors.Now(() => setup.Remove(machineId)));
    }

    public Task<Machine> RenameAsync(string machineId, string name, CancellationToken cancel = default)
    {
        return WithSetup(setup => BackendErrors.Now(() =>
            setup.Rename(machineId, name) with { Connection = _links?.Find(machineId)?.State }));
    }

    public Task<bool> CancelAsync(string run, CancellationToken cancel = default)
    {
        return WithSetup(setup => BackendErrors.Now(() => setup.Cancel(run)));
    }

    public Task EndSessionAsync(string session, CancellationToken cancel = default)
    {
        return WithSetup(setup => BackendErrors.Now(() => setup.EndSession(session)));
    }

    private Task<T> WithSetup<T>(Func<IServerSetupService, Task<T>> call)
    {
        return _setup is null ? Task.FromException<T>(Refusal()) : call(_setup);
    }

    private Task WithSetup(Func<IServerSetupService, Task> call)
    {
        return _setup is null ? Task.FromException(Refusal()) : call(_setup);
    }

    private static BackendException Refusal()
    {
        return new BackendException(BackendErrorCode.Unsupported, "This backend sets no server up.");
    }
}
