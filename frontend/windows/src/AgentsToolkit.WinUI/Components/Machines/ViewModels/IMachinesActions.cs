using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.WinUI.Components.Machines.ViewModels;

/// <summary>
///     What the machines' screens ask of the shell (AgentActions over the backend's <c>machines.*</c>): the calls of
///     adding, updating and cleaning a server, which fail with the backend's <c>BackendException</c> for the screen to
///     word, the dialogs and pickers, and the runs' progress. Called and raised on the UI thread.
/// </summary>
public interface IMachinesActions
{
    /// <summary>This tray's build (<c>&lt;Version&gt;+&lt;commit&gt;</c>): what an update puts on a server.</summary>
    string ThisBuild { get; }

    /// <summary>A step of some run as it goes (<c>machines.progress</c>); a screen keeps the reports of its own run.</summary>
    event Action<MachineProgress>? Progress;

    Task<HostKeyOffer> HostKeyAsync(string address, int port);

    Task<HostKeyOffer> TrustHostKeyAsync(string address, int port, string fingerprint);

    Task<IReadOnlyList<PublicKeyFile>> PublicKeysAsync();

    Task<PublicKeyFile> CreateKeyAsync();

    /// <summary>The probe with the setup login, whose password lives for this call only.</summary>
    Task<MachineProbe> ProbeAsync(SetupLogin login);

    Task<MachineRunOutcome> SetUpAsync(string run, string session, SetupRequest request);

    Task<MachineRunOutcome> UpdateAsync(string run, string machineId);

    Task<MachineRunOutcome> CleanAsync(string run, string? machineId, string? session, CleanData data);

    /// <summary>Cancels a run; false when none was (it ended, or the backend could not be asked: logged).</summary>
    Task<bool> CancelAsync(string run);

    /// <summary>The setup session is not needed any more (the window closed): its password is forgotten.</summary>
    void EndSession(string session);

    /// <summary>Renames a stored server; the error text, or null when it was renamed.</summary>
    Task<string?> RenameAsync(string machineId, string name);

    /// <summary>After a question, forgets a stored server here (nothing on it changes).</summary>
    Task RemoveAsync(Machine machine);

    /// <summary>A private key file the user picks; null when they cancel.</summary>
    Task<string?> PickKeyFileAsync();

    /// <summary>The Add machine window (opened, or brought forward).</summary>
    void OpenAddMachine();

    /// <summary>The Clean window of a stored server.</summary>
    void OpenClean(Machine machine);
}
