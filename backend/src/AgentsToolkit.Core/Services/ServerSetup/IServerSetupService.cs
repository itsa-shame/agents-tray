using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Services.ServerSetup;

/// <summary>
///     Setting a server up, updating and cleaning it (docs/remote-agents/PLAN.md, stage R3): the host key before the
///     first login, the user's public keys, the probe that opens a setup session, and the runs, each reporting its steps
///     as it goes (<see cref="Progress" />) and ending with an outcome whose failure is typed. The password of a setup
///     login lives in memory for its session only.
/// </summary>
public interface IServerSetupService
{
    /// <summary>A step of a run as it goes (raised on the run's thread).</summary>
    event EventHandler<MachineProgress>? Progress;

    /// <summary>The server's host key as it presents it now, and whether it is trusted already.</summary>
    /// <exception cref="ArgumentException">An address or port ssh would not read.</exception>
    HostKeyOffer HostKey(string address, int port);

    /// <summary>
    ///     The key trusted (the tray's known hosts) when the server still presents the one with
    ///     <paramref name="fingerprint" />; else the offer of what it presents now, untrusted.
    /// </summary>
    /// <exception cref="ArgumentException">An address or port ssh would not read.</exception>
    /// <exception cref="IOException">The tray's known hosts cannot be written.</exception>
    HostKeyOffer TrustHostKey(string address, int port, string fingerprint);

    /// <summary>The user's public keys (<c>~/.ssh/*.pub</c>).</summary>
    IReadOnlyList<PublicKeyFile> PublicKeys();

    /// <summary>A new ed25519 pair in the user's key folder, under a name no file has.</summary>
    /// <exception cref="IOException">No ssh-keygen, or it did not make the pair.</exception>
    PublicKeyFile CreateKey();

    /// <summary>What the setup login finds; a session for setUp and clean when it reaches root.</summary>
    /// <exception cref="ArgumentException">A login value ssh would not read, or what its kind needs is missing.</exception>
    Task<MachineProbe> ProbeAsync(SetupLogin login, CancellationToken cancel = default);

    /// <exception cref="ArgumentException">A run id already in use or not one, or a request that does not read.</exception>
    Task<MachineRunOutcome> SetUpAsync(string run, string session, SetupRequest request);

    /// <exception cref="ArgumentException">A run id already in use or not one, or no stored server of that id.</exception>
    Task<MachineRunOutcome> UpdateAsync(string run, string machineId);

    /// <summary>Through the stored server's helper with the key, or through a session's setup login when one is named.</summary>
    /// <exception cref="ArgumentException">A run id already in use or not one, neither a server nor a session, or an unknown server.</exception>
    Task<MachineRunOutcome> CleanAsync(string run, string? machineId, string? session, CleanData data);

    /// <summary>A stored server forgotten here (its folder mappings and the tray's host key lines too); nothing on the server changes.</summary>
    /// <exception cref="ArgumentException">No stored server of that id.</exception>
    /// <exception cref="IOException">The change could not be saved.</exception>
    void Remove(string machineId);

    /// <summary>A stored server's name changed here (its id, its link and the server stay as they are); the machine as stored.</summary>
    /// <exception cref="ArgumentException">No stored server of that id, or a name that is not one (<see cref="Machine.CheckedName" />).</exception>
    /// <exception cref="IOException">The change could not be saved.</exception>
    Machine Rename(string machineId, string name);

    /// <summary>Cancels a run; false when none of that id runs.</summary>
    bool Cancel(string run);

    /// <summary>Ends a setup session and forgets its password; nothing when there is none.</summary>
    void EndSession(string session);
}
