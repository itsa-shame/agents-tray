using System.ComponentModel;
using System.Windows.Input;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.WinUI.Components.Machines.Helpers;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using AgentsToolkit.WinUI.Components.Subscriptions.Helpers;
using AgentsToolkit.WinUI.Components.Subscriptions.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Subscriptions.ViewModels;

/// <summary>
///     The machine step: this computer, each stored server (one that is not connected cannot be chosen and says why),
///     "A new server…"; each says whether the agent is there. Until the person picks one, the first machine that has the
///     agent is chosen, else this computer. Next goes to the agent's install where it is missing, to Add machine's steps
///     for a new server (embedded, with the agent ticked), else to the subscription.
/// </summary>
public sealed partial class AddSubscriptionViewModel
{
    /// <summary>"Which machine the Codex subscription is for. …"</summary>
    public string MachineStepHelp => Texts.Fill(T.MachineStepHelp, AgentName);

    public IReadOnlyList<MachineOption> MachineOptions
    {
        get => _machineOptions;
        private set => SetList(ref _machineOptions, value);
    }

    /// <summary>A new server's steps while they run (Add machine's view model, embedded); null before and after.</summary>
    public AddMachineViewModel? Server
    {
        get => _server;
        private set => Set(ref _server, value);
    }

    /// <summary>Next: a new server, or a machine that can be asked now and whose agents are known.</summary>
    public bool CanNext => IsMachineStep && (_choice == MachineOption.NewServer ||
                                             (Offer(_choice) is { IsEnabled: true, Installed: not null }));

    public ICommand NextCommand { get; }

    private readonly ICommand _choose;
    private string _choice = MachineIds.Local;
    private bool _chosenByPerson;
    private IReadOnlyList<MachineOption> _machineOptions = [];
    private IReadOnlyList<MachineOffer> _offers = [];
    private AddMachineViewModel? _server;

    /// <summary>The server this window set up, as its setup stored it (named before the machines list it).</summary>
    private Machine? _setUp;

    /// <summary>The machine the subscription is for once the machine step is left: null for this computer.</summary>
    private string? _target;

    private void ShowMachines()
    {
        _offers = Offers();
        if (!_chosenByPerson || _offers.All(offer => offer.Value != _choice)) _choice = DefaultChoice();

        MachineOptions = _offers.Select(offer => new MachineOption(offer.Value, offer.Text, offer.Detail,
            offer.Value == _choice, offer.IsEnabled, _choose)).ToList();
    }

    /// <summary>This computer, the stored servers in their order, a new server.</summary>
    private IReadOnlyList<MachineOffer> Offers()
    {
        var localName = WizardMachines.LocalName(_facts);
        var local = new MachineOffer(MachineIds.Local,
            localName.Length > 0 ? Texts.Fill(T.ThisComputerOption, localName) : T.ThisComputer,
            AgentDetail(MachineIds.Local), true, WizardMachines.IsInstalled(_facts, MachineIds.Local, Agent));
        var servers = _facts.Machines.Where(machine => !machine.IsLocal).Select(ServerOffer);
        var created = new MachineOffer(MachineOption.NewServer, T.NewServerOption,
            Texts.Fill(T.NewServerNote, AgentName), true, null);
        return [local, .. servers, created];
    }

    private MachineOffer ServerOffer(Machine server)
    {
        var address = MachineStates.Address(server.Endpoint);
        if (!MachineStates.IsAvailable(server))
            return new MachineOffer(server.Id, server.Name, $"{address} · {MachineStates.UnavailableText(server, T)}",
                false, null);

        return new MachineOffer(server.Id, server.Name, $"{address} · {AgentDetail(server.Id)}", true,
            WizardMachines.IsInstalled(_facts, server.Id, Agent));
    }

    /// <summary>"Codex is installed", "Codex is not installed: the next step installs it", or "Reading…" while unknown.</summary>
    private string AgentDetail(string machineId)
    {
        return WizardMachines.IsInstalled(_facts, machineId, Agent) switch
        {
            true => Texts.Fill(T.AgentThere, AgentName),
            false => Texts.Fill(T.AgentMissing, AgentName),
            null => T.ReadingMachine
        };
    }

    private string DefaultChoice()
    {
        return _offers.FirstOrDefault(offer => offer.IsEnabled && offer.Installed == true)?.Value ?? MachineIds.Local;
    }

    private MachineOffer? Offer(string value)
    {
        return _offers.FirstOrDefault(offer => offer.Value == value);
    }

    /// <summary>The machine the window was opened for (a settings page's server): chosen as if picked, while it can be.</summary>
    public void Prefer(string machine)
    {
        ChooseMachine(machine);
    }

    private void ChooseMachine(string value)
    {
        if (!IsMachineStep || Offer(value) is not { IsEnabled: true }) return;

        _choice = value;
        _chosenByPerson = true;
        ShowMachines();
        Refresh();
    }

    /// <summary>The route the choice would take: a new server, an install, or straight to the subscription.</summary>
    private Route RouteOf(string choice)
    {
        if (choice == MachineOption.NewServer) return Route.NewServer;

        return Offer(choice)?.Installed == false ? Route.Install : Route.Direct;
    }

    private void Next()
    {
        if (!CanNext) return;

        if (_choice == MachineOption.NewServer)
        {
            StartServer();
            return;
        }

        _target = MachineIds.IsLocal(_choice) ? null : _choice;
        _route = RouteOf(_choice);
        if (_route == Route.Install)
            EnterInstall();
        else
            EnterSubscription();
    }

    /// <summary>Add machine's steps, kept while the person goes back to the machine step and returns.</summary>
    private void StartServer()
    {
        if (Server is null)
        {
            var server = _newServer(new AddMachineEmbedding(Agent, () => GoTo(AddSubscriptionStep.Machine), ServerReady));
            server.PropertyChanged += OnServerChanged;
            server.CloseRequested += (_, _) => RequestClose();
            Server = server;
        }

        _route = Route.NewServer;
        GoTo(AddSubscriptionStep.Server);
    }

    private void OnServerChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AddMachineViewModel.Step)) Refresh();
    }

    /// <summary>The new server is set up (with the agent): the subscription goes there.</summary>
    private void ServerReady(Machine machine)
    {
        _setUp = machine;
        _target = machine.Id;
        _choice = machine.Id;
        _chosenByPerson = true;
        _route = Route.NewServer;
        EnterSubscription();
    }

    /// <summary>A machine the step offers, with what is known of the agent there (null: not known yet).</summary>
    private sealed record MachineOffer(string Value, string Text, string Detail, bool IsEnabled, bool? Installed);
}
