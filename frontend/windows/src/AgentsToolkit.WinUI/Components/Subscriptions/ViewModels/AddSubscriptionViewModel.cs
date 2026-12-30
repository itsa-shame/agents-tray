using System.Windows.Input;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Components.Machines.Models;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Editors;
using AgentsToolkit.WinUI.Components.Subscriptions.Helpers;
using AgentsToolkit.WinUI.Components.Subscriptions.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Subscriptions.ViewModels;

/// <summary>
///     The Add subscription window (docs/remote-agents/ui.md, Add subscription), opened for one agent from the card's "+"
///     or the tray menu: the machine (this computer, a stored server, a new server), then the agent's install where it is
///     missing, or Add machine's steps for a new server (its own view model, embedded), then the subscription there —
///     another folder (Claude's, Codex's or Antigravity's), or the main subscription's sign-in. The shell pushes
///     the machines and the scan (<see cref="Show" />); the waits (an install, a sign-in, a server connecting) end when
///     they show what was waited for.
/// </summary>
public sealed partial class AddSubscriptionViewModel : ObservableObject
{
    public Texts T
    {
        get => _texts;
        private set => Set(ref _texts, value);
    }

    public AgentKind Agent { get; }

    public string AgentName => AgentKinds.DisplayName(Agent);

    /// <summary>The window's title: "Add Codex subscription".</summary>
    public string Title => T.AddSubscriptionFor(Agent);

    /// <summary>The step shown: Add machine's own while its steps run.</summary>
    public AddSubscriptionStep Step =>
        _page == AddSubscriptionStep.Server && Server is { } server ? StepOf(server.Step) : _page;

    public IReadOnlyList<WizardStepItem> Steps
    {
        get => _steps;
        private set => SetList(ref _steps, value);
    }

    public bool IsMachineStep => _page == AddSubscriptionStep.Machine;
    public bool IsAgentStep => _page == AddSubscriptionStep.Agent;
    public bool IsServerSteps => _page == AddSubscriptionStep.Server;
    public bool IsSubscriptionStep => _page == AddSubscriptionStep.Subscription;

    /// <summary>The window's own pages and buttons: hidden while Add machine's view shows its steps and buttons.</summary>
    public bool ShowOwnPage => !IsServerSteps;

    /// <summary>A wait or a call on its way: its text shows with a ring.</summary>
    public string BusyText
    {
        get => _busyText;
        private set
        {
            if (Set(ref _busyText, value)) Raise(nameof(IsBusy));
        }
    }

    public bool IsBusy => BusyText.Length > 0;

    /// <summary>The step's problem, worded; null for none.</summary>
    public string? Error
    {
        get => _error;
        private set
        {
            if (Set(ref _error, value)) Raise(nameof(HasError));
        }
    }

    public bool HasError => Error is not null;

    /// <summary>The raw text behind <see cref="Error" /> (the backend's words); never prose.</summary>
    public string ErrorDetail
    {
        get => _errorDetail;
        private set
        {
            if (Set(ref _errorDetail, value)) Raise(nameof(HasErrorDetail));
        }
    }

    public bool HasErrorDetail => ErrorDetail.Length > 0;

    /// <summary>Back: from the install or the subscription to the machine (Add machine's steps have their own Back).</summary>
    /// <summary>Back to the machine; not once the subscription is added (its browser profile's form).</summary>
    public bool CanGoBack => (IsAgentStep || IsSubscriptionStep) && !Folder.Busy && Form != SubscriptionForm.Browser;

    /// <summary>The last button: Close once the sign-in was seen, else Cancel.</summary>
    public string CloseText => SignedIn || Form == SubscriptionForm.Browser ? T.Close : T.Cancel;

    /// <summary>A new server's setup is running: Esc keeps the window, which also goes on in the backend if closed.</summary>
    public bool IsRunning => Server?.Run.IsRunning == true;

    public ICommand BackCommand { get; }
    public ICommand CloseCommand { get; }

    /// <summary>The window closes: Cancel, Close, a subscription added.</summary>
    public event EventHandler? CloseRequested;

    private readonly IAddSubscriptionActions _actions;
    private readonly Func<AddMachineEmbedding, AddMachineViewModel> _newServer;
    private string _busyText = "";
    private string? _error;
    private string _errorDetail = "";
    private MachineFacts _facts = MachineFacts.None;
    private AddSubscriptionStep _page = AddSubscriptionStep.Machine;
    private Route _route = Route.Direct;
    private IReadOnlyList<WizardStepItem> _steps = [];
    private Texts _texts;

    /// <param name="newServer">Makes Add machine's view model for a new server's steps inside this window.</param>
    public AddSubscriptionViewModel(AgentKind agent, IAddSubscriptionActions actions, Texts texts,
        Func<AddMachineEmbedding, AddMachineViewModel> newServer)
    {
        Agent = agent;
        _actions = actions;
        _texts = texts;
        _newServer = newServer;
        BackCommand = new RelayCommand(GoBack);
        CloseCommand = new RelayCommand(RequestClose);
        _choose = new RelayCommand<string>(ChooseMachine);
        NextCommand = new RelayCommand(Next);
        _chooseMethod = new RelayCommand<InstallMethod>(ChooseMethod);
        InstallCommand = new RelayCommand(Install);
        Folder = new AddFolderEditor(ConfirmFolderAsync, RequestClose);
        AddCommand = new RelayCommand(Add);
        SignInCommand = new RelayCommand(() => _ = SignInAsync());
        ChooseBrowserProfileCommand = new RelayCommand<string>(ChooseBrowserProfile);
        NewBrowserProfileCommand = new RelayCommand(() => _ = NewBrowserProfileAsync());
        Folder.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(AddFolderEditor.ConnectToolkit) && _seedsRead) _ = ReloadSeedsAsync();
            RaiseButtons();
        };
        ShowMachines();
        Refresh();
    }

    /// <summary>The machines and the last scan, as the shell has them now; a wait ends when they show its end.</summary>
    public void Show(MachineFacts facts)
    {
        _facts = facts;
        ShowMachines();
        if (IsAgentStep) FollowInstall();
        if (IsSubscriptionStep) FollowForm();
        Refresh();
    }

    public void ShowTexts(Texts texts)
    {
        T = texts;
        Server?.ShowTexts(texts);
        Folder.ShowTexts(texts);
        ShowMachines();
        if (IsAgentStep) ShowPick();
        Raise(nameof(Title));
        Raise(nameof(MachineStepHelp));
        Raise(nameof(InstallIntro));
        Raise(nameof(SignInIntro));
        Raise(nameof(DoneText));
        Raise(nameof(AddText));
        Refresh();
    }

    /// <summary>The window closed: a new server's session ends (its password forgotten).</summary>
    public void Closed()
    {
        Server?.Closed();
    }

    private void RequestClose()
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    private void GoBack()
    {
        if (!CanGoBack) return;

        if (IsSubscriptionStep && _route == Route.NewServer)
        {
            // The server is stored now: the machine step offers it, and "A new server…" starts afresh.
            Server?.Closed();
            Server = null;
        }

        GoTo(AddSubscriptionStep.Machine);
    }

    private void GoTo(AddSubscriptionStep page)
    {
        _page = page;
        Error = null;
        ErrorDetail = "";
        // A form belongs to its visit of the subscription step: the next one decides afresh.
        if (page != AddSubscriptionStep.Subscription) Form = SubscriptionForm.Waiting;
        if (page == AddSubscriptionStep.Machine) ShowMachines();
        Raise(nameof(IsMachineStep));
        Raise(nameof(IsAgentStep));
        Raise(nameof(IsServerSteps));
        Raise(nameof(IsSubscriptionStep));
        Raise(nameof(ShowOwnPage));
        Refresh();
    }

    /// <summary>The derived state: the header, the busy line, the buttons.</summary>
    private void Refresh()
    {
        Steps = StepItems();
        BusyText = IsAgentStep ? InstallBusyText() : IsSubscriptionStep ? FormBusyText() : "";
        Raise(nameof(Step));
        RaiseButtons();
    }

    private void RaiseButtons()
    {
        Raise(nameof(CanGoBack));
        Raise(nameof(CanNext));
        Raise(nameof(CanInstall));
        Raise(nameof(CanAdd));
        Raise(nameof(CanSignIn));
        Raise(nameof(CloseText));
    }

    /// <summary>The path's steps with the current one; on the machine step, the path the choice would take.</summary>
    private IReadOnlyList<WizardStepItem> StepItems()
    {
        var path = PathOf(IsMachineStep ? RouteOf(_choice) : _route);
        var at = Array.IndexOf(path, Step);
        return path.Select((step, index) =>
            new WizardStepItem(step, index + 1, StepTitle(step), index == at, index < at)).ToList();
    }

    private static AddSubscriptionStep[] PathOf(Route route)
    {
        return route switch
        {
            Route.NewServer =>
            [
                AddSubscriptionStep.Machine, AddSubscriptionStep.Server, AddSubscriptionStep.HostKey,
                AddSubscriptionStep.Access, AddSubscriptionStep.Check, AddSubscriptionStep.Install,
                AddSubscriptionStep.Subscription
            ],
            Route.Install => [AddSubscriptionStep.Machine, AddSubscriptionStep.Agent, AddSubscriptionStep.Subscription],
            _ => [AddSubscriptionStep.Machine, AddSubscriptionStep.Subscription]
        };
    }

    private static AddSubscriptionStep StepOf(AddMachineStep step)
    {
        return step switch
        {
            AddMachineStep.Server => AddSubscriptionStep.Server,
            AddMachineStep.HostKey => AddSubscriptionStep.HostKey,
            AddMachineStep.Access => AddSubscriptionStep.Access,
            AddMachineStep.Check => AddSubscriptionStep.Check,
            _ => AddSubscriptionStep.Install
        };
    }

    private string StepTitle(AddSubscriptionStep step)
    {
        return step switch
        {
            AddSubscriptionStep.Machine => T.StepMachine,
            AddSubscriptionStep.Agent => Texts.Fill(T.StepAgent, AgentName),
            AddSubscriptionStep.Server => T.StepServer,
            AddSubscriptionStep.HostKey => T.StepHostKey,
            AddSubscriptionStep.Access => T.StepAccess,
            AddSubscriptionStep.Check => T.StepCheck,
            AddSubscriptionStep.Install => T.StepInstall,
            _ => T.StepSubscription
        };
    }

    /// <summary>"on this computer" or "on build box", for the texts that name where something happens.</summary>
    private string Place(string? machineId)
    {
        return MachineIds.IsLocal(machineId) ? T.OnThisComputer : Texts.Fill(T.OnMachine, ServerName(machineId!));
    }

    /// <summary>A server's name: as stored, or as its setup gave it while the machines do not list it yet.</summary>
    private string ServerName(string machineId)
    {
        return WizardMachines.Server(_facts, machineId)?.Name ??
               (_setUp?.Id == machineId ? _setUp.Name : machineId);
    }

    /// <summary>How the window gets from the machine to the subscription.</summary>
    private enum Route
    {
        /// <summary>The agent is there already.</summary>
        Direct,

        /// <summary>The agent is installed first.</summary>
        Install,

        /// <summary>A new server is set up first (with the agent).</summary>
        NewServer
    }
}
