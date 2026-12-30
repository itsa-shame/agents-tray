using System.Windows.Input;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Components.Machines.Helpers;
using AgentsToolkit.WinUI.Components.Machines.Models;

namespace AgentsToolkit.WinUI.Components.Machines.ViewModels;

/// <summary>
///     The check step: the probe with the setup login (the password read from the view's box for this one call), then
///     what it found. A login the server or sudo refused goes back to the server step with the reason; a server that
///     cannot be set up as it is stays here with its refusal; a server part there already offers decision 20's choice
///     (update in place or set up again, else only Clean first, which cleans through the setup session and goes on).
/// </summary>
public sealed partial class AddMachineViewModel
{
    /// <summary>The reasons that are the login's or the way to the server: fixed on the server step.</summary>
    private static readonly HashSet<SetupFailureReason> LoginReasons =
    [
        SetupFailureReason.SshMissing, SetupFailureReason.HostKeyUnknown, SetupFailureReason.HostKeyChanged,
        SetupFailureReason.AuthenticationFailed, SetupFailureReason.PasswordExpired, SetupFailureReason.Unreachable,
        SetupFailureReason.SudoMissing, SetupFailureReason.SudoPasswordNeeded, SetupFailureReason.WrongPassword,
        SetupFailureReason.NotAllowed, SetupFailureReason.RequireTty
    ];

    public IReadOnlyList<ProbeFinding> Findings
    {
        get => _findings;
        private set => SetList(ref _findings, value);
    }

    /// <summary>Why the server cannot be set up as it is (the probe's failure), worded; empty for none.</summary>
    public string RefusalText
    {
        get => _refusalText;
        private set
        {
            if (Set(ref _refusalText, value)) Raise(nameof(HasRefusal));
        }
    }

    public string RefusalDetail
    {
        get => _refusalDetail;
        private set => Set(ref _refusalDetail, value);
    }

    public bool HasRefusal => RefusalText.Length > 0;

    /// <summary>Decision 20's text about the server part there; empty for none.</summary>
    public string ExistingText
    {
        get => _existingText;
        private set
        {
            if (Set(ref _existingText, value)) Raise(nameof(HasExisting));
        }
    }

    public bool HasExisting => ExistingText.Length > 0;

    /// <summary>What the set-up button says: Set up, Update in place, Set up again.</summary>
    public string SetUpText
    {
        get => _setUpText;
        private set => Set(ref _setUpText, value);
    }

    public bool CanSetUp => !IsBusy && _session is not null && _setUpAllowed && Clean is not { Run.IsRunning: true };

    /// <summary>Clean first is offered: a server part is there and the session can clean it.</summary>
    public bool CanCleanFirst => _session is not null && HasExisting && Clean is null;

    /// <summary>The clean of the server part there, through the setup session (Clean first); null until chosen.</summary>
    public CleanMachineViewModel? Clean
    {
        get => _clean;
        private set
        {
            if (!Set(ref _clean, value)) return;

            Raise(nameof(IsCleaningFirst));
            Raise(nameof(CanCleanFirst));
        }
    }

    public bool IsCleaningFirst => Clean is not null;

    public ICommand SetUpCommand { get; }
    public ICommand CleanFirstCommand { get; }

    private CleanMachineViewModel? _clean;
    private string _existingText = "";
    private IReadOnlyList<ProbeFinding> _findings = [];
    private bool _passwordUsed;
    private string _refusalDetail = "";
    private string _refusalText = "";
    private string? _session;
    private bool _setUpAllowed;
    private string _setUpText = "";

    private async Task CheckAsync()
    {
        if (!CanCheck || CheckedServer() is not { } server) return;

        if (Machine.CheckedName(Name) is null)
        {
            Error = T.MachineNameInvalid;
            return;
        }

        var password = _readPassword();
        if (password.Length == 0 && IsPasswordAuth && _passwordUsed)
        {
            // The box was cleared after the last probe: it needs the password again.
            PasswordAgain = true;
            Step = AddMachineStep.Server;
            Error = T.RetryNeedsPassword;
            return;
        }

        await ProbeAsync(server, password);
    }

    private async Task ProbeAsync((string Address, int Port, string User) server, string password)
    {
        EndSession();
        ForgetCheck();
        Step = AddMachineStep.Check;
        Busy(T.Checking);
        MachineProbe probe;
        try
        {
            probe = await _actions.ProbeAsync(new SetupLogin(server.Address, server.Port, server.User, Auth)
            {
                IdentityFile = IsKeyFileAuth ? KeyFile.Trim() : null,
                Password = password.Length > 0 ? password : null
            });
        }
        catch (BackendException error)
        {
            probe = new MachineProbe { Failure = new SetupFailure(SetupFailureReason.Failed, error.Message) };
        }
        finally
        {
            // The password lived for this call only.
            _clearPassword();
            _passwordUsed = password.Length > 0 || _passwordUsed;
            IsBusy = false;
        }

        ShowProbe(probe);
    }

    private void ShowProbe(MachineProbe probe)
    {
        _session = probe.Session;
        PasswordAgain = false;
        if (probe is { Session: null, Failure: { } failure } && LoginReasons.Contains(failure.Reason))
        {
            Step = AddMachineStep.Server;
            PasswordAgain = _passwordUsed && IsPasswordAuth;
            ShowFailure(failure);
            return;
        }

        Findings = probe.Session is null ? [] : ProbeFindings.Of(probe, ChosenAgents, T);
        RefusalText = probe.Failure is { } refusal ? T.FailureText(refusal.Reason) : "";
        RefusalDetail = probe.Failure?.Detail.Trim() ?? "";
        var existing = ExistingInstallChoices.AsksForChoice(probe) ? probe.Existing : null;
        ExistingText = existing is null ? "" : T.ExistingText(existing, _actions.ThisBuild);
        var action = existing is null ? (ExistingAction?)null : ExistingInstallChoices.SetUpAction(existing.Kind);
        _setUpAllowed = probe.Session is not null && probe.Failure is null && action != ExistingAction.CleanOnly;
        SetUpText = action switch
        {
            ExistingAction.UpdateInPlace => T.UpdateInPlace,
            ExistingAction.SetUpAgain => T.SetUpAgain,
            _ => T.SetUp
        };
        RaiseCheck();
    }

    /// <summary>Clean first: the clean's choices and run in place of the existing-install choice.</summary>
    private void StartCleanFirst()
    {
        if (!CanCleanFirst || _session is not { } session) return;

        var clean = new CleanMachineViewModel(_actions, T, Name.Trim(), null, session);
        clean.Cleaned += (_, _) =>
        {
            // The session stays open after a clean that ended well: the setup follows through it.
            ExistingText = "";
            RefusalText = "";
            RefusalDetail = "";
            _setUpAllowed = true;
            SetUpText = T.SetUp;
            RaiseCheck();
        };
        clean.Run.PropertyChanged += (_, _) =>
        {
            // A clean through the session that failed ends the session: a new probe opens another.
            if (clean.Run is { IsRunning: false, HasFailure: true }) _session = null;
            RaiseCheck();
        };
        Clean = clean;
        RaiseCheck();
    }

    private void ForgetCheck()
    {
        Findings = [];
        RefusalText = "";
        RefusalDetail = "";
        ExistingText = "";
        _setUpAllowed = false;
        // Greyed out while the check runs, with its usual text rather than an empty button.
        SetUpText = T.SetUp;
        Clean?.Detach();
        Clean = null;
        RaiseCheck();
    }

    private void RaiseCheck()
    {
        Raise(nameof(CanSetUp));
        Raise(nameof(CanCleanFirst));
    }
}
