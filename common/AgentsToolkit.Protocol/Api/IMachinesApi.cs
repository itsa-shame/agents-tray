using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Protocol.Api;

/// <summary>
///     The machines agents run on: this computer and the servers added in the settings. What belongs to a machine carries
///     its id, and a call about it names it; an absent id is this computer. A server is added, updated and cleaned here
///     (docs/remote-agents/PLAN.md, R3): the host key confirmed, the user's public key chosen, a probe with the setup
///     login (which opens a session holding its password), then a run whose steps come as <see cref="Progress" /> and
///     whose outcome says, typed, why it failed. The clients need no ssh of their own.
/// </summary>
public interface IMachinesApi
{
    /// <summary>A step of a run as it goes (<c>machines.progress</c>).</summary>
    event EventHandler<MachineProgress>? Progress;

    /// <summary>The stored servers changed (<c>machines.changed</c>).</summary>
    event EventHandler<MachinesChange>? Changed;

    /// <summary>This computer first, then the stored servers in the order they were added.</summary>
    Task<IReadOnlyList<Machine>> ListAsync(CancellationToken cancel = default);

    /// <summary>The server's host key as it presents it now, for the user to confirm; nothing is trusted.</summary>
    Task<HostKeyOffer> HostKeyAsync(string address, int port, CancellationToken cancel = default);

    /// <summary>The key trusted when the server still presents the one of <paramref name="fingerprint" />.</summary>
    Task<HostKeyOffer> TrustHostKeyAsync(string address, int port, string fingerprint, CancellationToken cancel = default);

    /// <summary>The user's public keys (<c>~/.ssh/*.pub</c>), one of which the service user gets.</summary>
    Task<IReadOnlyList<PublicKeyFile>> PublicKeysAsync(CancellationToken cancel = default);

    /// <summary>A new ed25519 key pair in <c>~/.ssh</c>, under a name no file has.</summary>
    Task<PublicKeyFile> CreateKeyAsync(CancellationToken cancel = default);

    /// <summary>What the setup login finds on the server, and a setup session when it reaches root.</summary>
    Task<MachineProbe> ProbeAsync(SetupLogin login, CancellationToken cancel = default);

    /// <summary>Sets the server of <paramref name="session" /> up; the session ends with it, whatever the result.</summary>
    /// <param name="run">The run's id, chosen by the client: its progress carries it, <c>machines.cancel</c> names it.</param>
    Task<MachineRunOutcome> SetUpAsync(string run, string session, SetupRequest request, CancellationToken cancel = default);

    /// <summary>Updates a stored server to this tray's build with the key alone.</summary>
    Task<MachineRunOutcome> UpdateAsync(string run, string machineId, CancellationToken cancel = default);

    /// <summary>
    ///     Cleans a server: a stored one through its root helper with the key (<paramref name="machineId" />), or through a
    ///     setup session's login (<paramref name="session" />: another install's, a broken one, one whose helper is gone).
    ///     The machine is forgotten here afterwards.
    /// </summary>
    Task<MachineRunOutcome> CleanAsync(string run, string? machineId, string? session, CleanData data,
        CancellationToken cancel = default);

    /// <summary>Forgets a stored server here; nothing on the server changes.</summary>
    Task RemoveAsync(string machineId, CancellationToken cancel = default);

    /// <summary>
    ///     A stored server's name changed here (trimmed, 1 to 40, one line); its id, its link and the server stay as they
    ///     are. The machine as stored now; <c>machines.changed</c> follows.
    /// </summary>
    Task<Machine> RenameAsync(string machineId, string name, CancellationToken cancel = default);

    /// <summary>Cancels a run; false when none of that id runs.</summary>
    Task<bool> CancelAsync(string run, CancellationToken cancel = default);

    /// <summary>Ends a setup session: its password is forgotten.</summary>
    Task EndSessionAsync(string session, CancellationToken cancel = default);
}
