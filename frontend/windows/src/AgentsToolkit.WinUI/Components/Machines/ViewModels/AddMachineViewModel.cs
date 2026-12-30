using System.Windows.Input;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Components.Machines.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Machines.ViewModels;

/// <summary>
///     The Add machine window (docs/remote-agents/PLAN.md, Setting a machine up; docs/remote-agents/ui.md): a flow of
///     steps — the server and its login, the host key confirmed, the name, the key and the agents with decision 22's note,
///     the probe's findings (a refusal worded with what to do; a server part there already offers decision 20's choice),
///     then the setup's steps with their output, Cancel, and Retry after a failure. The password never enters this view
///     model: the view's password box is read at the probe's call only and cleared when it returns and when the window
///     closes (<see cref="AttachPassword" />).
/// </summary>
public sealed partial class AddMachineViewModel : ObservableObject
{
    private static readonly AddMachineStep[] Order =
    [
        AddMachineStep.Server, AddMachineStep.HostKey, AddMachineStep.Access, AddMachineStep.Check,
        AddMachineStep.Install
    ];

    public Texts T
    {
        get => _texts;
        private set => Set(ref _texts, value);
    }

    public AddMachineStep Step
    {
        get => _step;
        private set
        {
            if (!Set(ref _step, value)) return;

            Error = null;
            ErrorDetail = "";
            RaiseSteps();
        }
    }

    public IReadOnlyList<AddStepItem> Steps
    {
        get => _steps;
        private set => SetList(ref _steps, value);
    }

    public bool IsServerStep => Step == AddMachineStep.Server;
    public bool IsHostKeyStep => Step == AddMachineStep.HostKey;
    public bool IsAccessStep => Step == AddMachineStep.Access;
    public bool IsCheckStep => Step == AddMachineStep.Check;
    public bool IsInstallStep => Step == AddMachineStep.Install;

    /// <summary>A call is on its way (the host key, the keys, the probe): its text shows and the buttons wait.</summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (Set(ref _isBusy, value)) RaiseButtons();
        }
    }

    public string BusyText
    {
        get => _busyText;
        private set => Set(ref _busyText, value);
    }

    /// <summary>The current step's problem, worded with what to do; null for none.</summary>
    public string? Error
    {
        get => _error;
        private set
        {
            if (Set(ref _error, value)) Raise(nameof(HasError));
        }
    }

    public bool HasError => Error is not null;

    /// <summary>The raw text behind <see cref="Error" /> (ssh's or the server's words); never prose.</summary>
    public string ErrorDetail
    {
        get => _errorDetail;
        private set
        {
            if (Set(ref _errorDetail, value)) Raise(nameof(HasErrorDetail));
        }
    }

    public bool HasErrorDetail => ErrorDetail.Length > 0;

    /// <summary>Back: to the step before; on the Server step only inside another flow (its step before).</summary>
    public bool CanGoBack => !IsBusy && Step switch
    {
        AddMachineStep.Server => IsEmbedded,
        AddMachineStep.Install => false,
        _ => true
    };

    /// <summary>The steps run inside another flow (<see cref="AddMachineEmbedding" />), which draws the step header.</summary>
    public bool IsEmbedded => _embedding is not null;

    public bool ShowStepHeader => !IsEmbedded;

    public ICommand BackCommand { get; }

    /// <summary>The window closes (Close after the run, Cancel before it): the shell closes it.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>A server was set up: its machine as stored (the shell shows it in Settings › Machines).</summary>
    public event EventHandler<Domain.Config.Machines.Machine>? MachineAdded;

    private readonly IMachinesActions _actions;
    private readonly AddMachineEmbedding? _embedding;
    private string _busyText = "";
    private string? _error;
    private string _errorDetail = "";
    private bool _isBusy;
    private AddMachineStep _step;
    private IReadOnlyList<AddStepItem> _steps = [];
    private Texts _texts;

    /// <param name="agentsHere">The agents installed on this computer: the ones the form offers to install, ticked.</param>
    /// <param name="embedding">The flow the steps run inside; null for the Add machine window of its own.</param>
    public AddMachineViewModel(IMachinesActions actions, Texts texts, IReadOnlyList<AgentKind> agentsHere,
        AddMachineEmbedding? embedding = null)
    {
        _actions = actions;
        _texts = texts;
        _embedding = embedding;
        _chosenAgents = agentsHere.Count > 0 ? agentsHere.ToHashSet() : [AgentKind.Claude];
        if (embedding is not null) _chosenAgents.Add(embedding.RequiredAgent);
        Run = new RunViewModel(texts);
        BackCommand = new RelayCommand(GoBack);
        ChooseAuthCommand = new RelayCommand<SetupAuth>(ChooseAuth);
        BrowseKeyCommand = new RelayCommand(() => _ = BrowseKeyAsync());
        NextCommand = new RelayCommand(() => _ = ReadHostKeyAsync());
        TrustCommand = new RelayCommand(() => _ = TrustAsync());
        ChooseKeyCommand = new RelayCommand<string>(path => SelectedKey = path);
        NewKeyCommand = new RelayCommand(() => _ = CreateKeyAsync());
        ToggleAgentsSudoCommand = new RelayCommand(() => AgentsSudo = !AgentsSudo);
        _toggleAgent = new RelayCommand<AgentKind>(ToggleAgent);
        CheckCommand = new RelayCommand(() => _ = CheckAsync());
        SetUpCommand = new RelayCommand(() => _ = SetUpAsync());
        CleanFirstCommand = new RelayCommand(StartCleanFirst);
        CancelRunCommand = new RelayCommand(() => _ = CancelRunAsync());
        RetryCommand = new RelayCommand(() => _ = RetryAsync());
        CloseCommand = new RelayCommand(() => CloseRequested?.Invoke(this, EventArgs.Empty));
        ContinueCommand = new RelayCommand(Continue);
        actions.Progress += Run.Apply;
        ShowAgents();
        RaiseSteps();
    }

    /// <summary>
    ///     The view's password box: read only when the probe's login is made, cleared when the probe returns and when the
    ///     window closes. Not a property of this view model, so the password is never kept here.
    /// </summary>
    public void AttachPassword(Func<string> read, Action clear)
    {
        _readPassword = read;
        _clearPassword = clear;
    }

    /// <summary>The window closed: the setup session ends (its password forgotten), the box is cleared, reports go.</summary>
    public void Closed()
    {
        EndSession();
        _clearPassword();
        _actions.Progress -= Run.Apply;
        Clean?.Detach();
    }

    public void ShowTexts(Texts texts)
    {
        T = texts;
        Run.ShowTexts(texts);
        Clean?.ShowTexts(texts);
        ShowAgents();
        RaiseSteps();
        Raise(nameof(PasswordLabel));
    }

    private void GoBack()
    {
        if (!CanGoBack) return;

        if (Step == AddMachineStep.Server)
        {
            _embedding?.Leave();
            return;
        }

        Step = Step switch
        {
            AddMachineStep.Check => AddMachineStep.Access,
            AddMachineStep.Access => AddMachineStep.HostKey,
            _ => AddMachineStep.Server
        };
    }

    /// <summary>A call's problem: the reason worded, its detail apart.</summary>
    private void ShowFailure(SetupFailure failure)
    {
        Error = T.FailureText(failure.Reason);
        ErrorDetail = failure.Detail.Trim();
    }

    private void Busy(string text)
    {
        BusyText = text;
        IsBusy = true;
        Error = null;
        ErrorDetail = "";
    }

    private void RaiseSteps()
    {
        var at = Array.IndexOf(Order, Step);
        Steps = Order.Select((step, index) => new AddStepItem(step, StepTitle(step), index == at, index < at)).ToList();
        Raise(nameof(IsServerStep));
        Raise(nameof(IsHostKeyStep));
        Raise(nameof(IsAccessStep));
        Raise(nameof(IsCheckStep));
        Raise(nameof(IsInstallStep));
        RaiseButtons();
    }

    private void RaiseButtons()
    {
        Raise(nameof(CanGoBack));
        Raise(nameof(CanCheck));
        Raise(nameof(CanSetUp));
    }

    private string StepTitle(AddMachineStep step)
    {
        return step switch
        {
            AddMachineStep.Server => T.StepServer,
            AddMachineStep.HostKey => T.StepHostKey,
            AddMachineStep.Access => T.StepAccess,
            AddMachineStep.Check => T.StepCheck,
            _ => T.StepInstall
        };
    }
}
