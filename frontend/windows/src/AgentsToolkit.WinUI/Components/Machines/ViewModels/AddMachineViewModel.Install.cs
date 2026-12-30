using System.Windows.Input;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Components.Machines.Helpers;
using AgentsToolkit.WinUI.Resources;
using AgentsToolkit.WinUI.Components.Machines.Models;

namespace AgentsToolkit.WinUI.Components.Machines.ViewModels;

/// <summary>
///     The install step: the setup through the probe's session, its steps and output as they come, Cancel while it runs,
///     then how it ended. A failed setup ends its session (decision 10: the password is gone), so Retry probes again —
///     from the server step when the password has to be typed again — and the setup is run anew (it is idempotent).
/// </summary>
public sealed partial class AddMachineViewModel
{
    public RunViewModel Run { get; }

    public bool Succeeded
    {
        get => _succeeded;
        private set
        {
            if (!Set(ref _succeeded, value)) return;

            Raise(nameof(CanRetry));
            Raise(nameof(CanContinue));
        }
    }

    /// <summary>Inside another flow, once the server is set up: Next goes on there with it.</summary>
    public bool CanContinue => IsEmbedded && Succeeded && _added is not null;

    public string DoneText
    {
        get => _doneText;
        private set => Set(ref _doneText, value);
    }

    public bool CanRetry => !Run.IsRunning && Run.HasFailure && !Succeeded;

    /// <summary>The run's Cancel; Retry after a failure; Close when it ended.</summary>
    public ICommand CancelRunCommand { get; }
    public ICommand RetryCommand { get; }
    public ICommand CloseCommand { get; }

    /// <summary>Next after the setup inside another flow (<see cref="CanContinue" />).</summary>
    public ICommand ContinueCommand { get; }

    private Domain.Config.Machines.Machine? _added;
    private string _doneText = "";
    private bool _succeeded;

    private async Task SetUpAsync()
    {
        if (!CanSetUp || _session is not { } session || SelectedKey is not { } key ||
            Machine.CheckedName(Name) is not { } name) return;

        var agents = ChosenAgents;
        var run = "add-" + Guid.NewGuid().ToString("N");
        Step = AddMachineStep.Install;
        Run.Start(run, RunSteps.SetUp(agents));
        Raise(nameof(CanRetry));
        MachineRunOutcome outcome;
        try
        {
            outcome = await _actions.SetUpAsync(run, session,
                new SetupRequest(name, key, agents, AgentsSudo ? true : null));
        }
        catch (BackendException error)
        {
            outcome = MachineRunOutcome.Failed(new SetupFailure(SetupFailureReason.Failed, error.Message));
        }
        finally
        {
            // A setup ends its session whatever the result.
            _session = null;
        }

        Run.End(outcome.Failure);
        _added = outcome.Succeeded ? outcome.Machine : null;
        Succeeded = outcome.Succeeded;
        DoneText = outcome.Succeeded ? Texts.Fill(T.SetUpDone, outcome.Machine?.Name ?? name) : "";
        Raise(nameof(CanRetry));
        Raise(nameof(CanContinue));
        if (outcome.Machine is { } machine) MachineAdded?.Invoke(this, machine);
    }

    private void Continue()
    {
        if (CanContinue && _added is { } machine) _embedding?.Continue(machine);
    }

    private async Task CancelRunAsync()
    {
        if (!Run.CanCancel || Run.Id is not { } run) return;

        Run.Cancelling();
        if (!await _actions.CancelAsync(run)) Run.CancelRefused();
    }

    /// <summary>Retry: a new probe (the password typed again where the login needs it), then Set up again.</summary>
    private async Task RetryAsync()
    {
        if (!CanRetry) return;

        Run.Reset();
        Raise(nameof(CanRetry));
        if (IsPasswordAuth || _passwordUsed)
        {
            PasswordAgain = true;
            Step = AddMachineStep.Server;
            Error = T.RetryNeedsPassword;
            return;
        }

        if (CheckedServer() is { } server) await ProbeAsync(server, "");
    }
}
