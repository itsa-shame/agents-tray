using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Resources;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     The machines' screens' calls (docs/remote-agents/ui.md): adding, updating, cleaning, renaming and removing a server
///     over the backend's <c>machines.*</c>, the key file picker, and the runs' progress handed on on the UI thread. The
///     setup login's password passes through <see cref="ProbeAsync" /> only and is never logged (SetupLogin's own text
///     leaves it out).
/// </summary>
public sealed partial class AgentActions
{
    public string ThisBuild => BackendBuild.Current;

    /// <summary>Opens the Add machine window (the shell sets it).</summary>
    public Action OpenAddMachineWindow { get; set; } = () => { };

    /// <summary>Opens the Clean window of a stored server (the shell sets it).</summary>
    public Action<Machine> OpenCleanWindow { get; set; } = _ => { };

    /// <summary>Opens the Add subscription window for an agent, a machine offered first (the shell sets it).</summary>
    public Action<string?, AgentKind> OpenAddSubscriptionWindow { get; set; } = (_, _) => { };

    /// <summary>A step of a run as it goes, on the UI thread (the shell forwards <c>machines.progress</c>).</summary>
    public event Action<MachineProgress>? Progress;

    public void OpenAddMachine()
    {
        OpenAddMachineWindow();
    }

    public void OpenClean(Machine machine)
    {
        OpenCleanWindow(machine);
    }

    public void OpenAddSubscription(string? machineId, AgentKind agent)
    {
        OpenAddSubscriptionWindow(machineId, agent);
    }

    /// <summary>The shell hands on <c>machines.progress</c> here, on the UI thread.</summary>
    public void ReportProgress(MachineProgress progress)
    {
        Progress?.Invoke(progress);
    }

    public Task<HostKeyOffer> HostKeyAsync(string address, int port)
    {
        return backend.Machines.HostKeyAsync(address, port);
    }

    public Task<HostKeyOffer> TrustHostKeyAsync(string address, int port, string fingerprint)
    {
        return backend.Machines.TrustHostKeyAsync(address, port, fingerprint);
    }

    public Task<IReadOnlyList<PublicKeyFile>> PublicKeysAsync()
    {
        return backend.Machines.PublicKeysAsync();
    }

    public Task<PublicKeyFile> CreateKeyAsync()
    {
        return backend.Machines.CreateKeyAsync();
    }

    public Task<MachineProbe> ProbeAsync(SetupLogin login)
    {
        _logger.LogInformation("machines: probe {Login}", login);
        return backend.Machines.ProbeAsync(login);
    }

    public Task<MachineRunOutcome> SetUpAsync(string run, string session, SetupRequest request)
    {
        _logger.LogInformation("machines: set up {Name} ({Run})", request.Name, run);
        return backend.Machines.SetUpAsync(run, session, request);
    }

    public Task<MachineRunOutcome> UpdateAsync(string run, string machineId)
    {
        _logger.LogInformation("machines: update {Machine} ({Run})", machineId, run);
        return backend.Machines.UpdateAsync(run, machineId);
    }

    public Task<MachineRunOutcome> CleanAsync(string run, string? machineId, string? session, CleanData data)
    {
        _logger.LogInformation("machines: clean {Machine} ({Run}, {Data})", machineId ?? "through a setup session", run,
            data);
        return backend.Machines.CleanAsync(run, machineId, session, data);
    }

    public async Task<bool> CancelAsync(string run)
    {
        try
        {
            return await backend.Machines.CancelAsync(run);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "machines: could not cancel the run {Run}", run);
            return false;
        }
    }

    public void EndSession(string session)
    {
        _ = EndSessionAsync(session);
    }

    public async Task<string?> RenameAsync(string machineId, string name)
    {
        try
        {
            await backend.Machines.RenameAsync(machineId, name);
            return null;
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "machines: could not rename {Machine}", machineId);
            return error.Code == BackendErrorCode.InvalidArgument ? T.MachineNameInvalid : $"{T.ActionError}: {error.Message}";
        }
    }

    public async Task RemoveAsync(Machine machine)
    {
        if (!await ConfirmAsync(Texts.Fill(T.RemoveMachineTitle, machine.Name), T.RemoveMachineText,
                T.RemoveMachineConfirm)) return;

        try
        {
            await backend.Machines.RemoveAsync(machine.Id);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "machines: could not remove {Machine}", machine.Id);
            await InfoAsync(T.ActionError, error.Message);
        }
    }

    public async Task<string?> PickKeyFileAsync()
    {
        using (host.HoldOpen())
        {
            return host.PickerOwner is { } window ? await shell.PickFileAsync(window) : null;
        }
    }

    private async Task EndSessionAsync(string session)
    {
        try
        {
            await backend.Machines.EndSessionAsync(session);
        }
        catch (BackendException error)
        {
            // The session ends by itself after 30 minutes; the password goes with it then.
            _logger.LogWarning("machines: the setup session could not be ended now: {Message}", error.Message);
        }
    }
}
