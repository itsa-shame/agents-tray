using System.Windows.Input;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Components.Subscriptions.Helpers;
using AgentsToolkit.WinUI.Components.Subscriptions.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Subscriptions.ViewModels;

/// <summary>
///     The agent's install, where the chosen machine lacks it: the methods (its own installer first, as Settings ›
///     Installations offers them), the command the picked one runs, Install (a terminal there), then a wait until the scan
///     finds the agent, which goes on to the subscription. Install can be pressed again (a closed terminal, another
///     method).
/// </summary>
public sealed partial class AddSubscriptionViewModel
{
    /// <summary>"Codex is not installed on build box. A terminal there runs the command below…"</summary>
    public string InstallIntro => Texts.Fill(T.InstallAgentIntro, AgentName, Place(_target));

    public IReadOnlyList<MethodOption> MethodOptions
    {
        get => _methodOptions;
        private set => SetList(ref _methodOptions, value);
    }

    /// <summary>The command the picked method runs in the terminal, or why it cannot.</summary>
    public string InstallHelp
    {
        get => _installHelp;
        private set => Set(ref _installHelp, value);
    }

    public bool CanInstall => IsAgentStep && _pick.CanInstall;

    public ICommand InstallCommand { get; }

    private readonly ICommand _chooseMethod;
    private string _installHelp = "";
    private bool _installStarted;
    private InstallMethod? _method;
    private IReadOnlyList<MethodOption> _methodOptions = [];
    private IReadOnlyList<InstallMethod>? _methods;
    private InstallPick _pick = InstallPick.None;
    private HashSet<InstallMethod> _planning = [];
    private IReadOnlyDictionary<InstallMethod, SwitchPlan> _plans = new Dictionary<InstallMethod, SwitchPlan>();

    private void EnterInstall()
    {
        _methods = null;
        _method = null;
        _plans = new Dictionary<InstallMethod, SwitchPlan>();
        _planning = [];
        _installStarted = false;
        GoTo(AddSubscriptionStep.Agent);
        ShowPick();
        Raise(nameof(InstallIntro));
        _ = LoadMethodsAsync(_target);
    }

    private async Task LoadMethodsAsync(string? machine)
    {
        IReadOnlyList<InstallMethod> methods;
        try
        {
            methods = await _actions.InstallMethodsAsync(machine, Agent);
        }
        catch (BackendException error)
        {
            methods = [];
            Error = Texts.Fill(T.InstallMethodsFailed, AgentName);
            ErrorDetail = error.Message;
        }

        // The person went back meanwhile, or to another machine.
        if (!IsAgentStep || machine != _target) return;

        _methods = methods;
        if (methods.Count == 0 && Error is null) Error = Texts.Fill(T.InstallNoMethod, AgentName, Place(machine));
        ShowPick();
        Refresh();
    }

    /// <summary>The methods with the picked one and the line under them; a plan not made yet is asked for.</summary>
    private void ShowPick()
    {
        _pick = InstallPicks.Pick(_methods, _method, PlanOf, T);
        MethodOptions = _pick.Options.Select(option =>
            new MethodOption(option.Method, option.Text, option.Method == _pick.Method, _chooseMethod)).ToList();
        InstallHelp = _pick.Help;
        RaiseButtons();
    }

    private SwitchPlan? PlanOf(InstallMethod method)
    {
        if (_plans.TryGetValue(method, out var plan)) return plan;

        if (_planning.Add(method)) _ = LoadPlanAsync(_target, method);
        // A plan that came at once (no wait for the backend) is used now.
        return _plans.GetValueOrDefault(method);
    }

    private async Task LoadPlanAsync(string? machine, InstallMethod method)
    {
        SwitchPlan plan;
        try
        {
            plan = await _actions.PlanInstallAsync(machine, Agent, method);
        }
        catch (BackendException)
        {
            // A plan the backend cannot make shows as one that cannot run (as on the Installations page).
            plan = new SwitchPlan.Unsupported(SwitchBlock.UnknownInstall);
        }

        if (!IsAgentStep || machine != _target) return;

        _plans = new Dictionary<InstallMethod, SwitchPlan>(_plans) { [method] = plan };
        ShowPick();
    }

    private void ChooseMethod(InstallMethod method)
    {
        _method = method;
        ShowPick();
    }

    private void Install()
    {
        if (!CanInstall || _pick.Method is not { } method) return;

        _actions.InstallAgent(_target, Agent, method);
        _installStarted = true;
        Refresh();
    }

    /// <summary>The scan finds the agent there (installed by the terminal, or by anyone): on to the subscription.</summary>
    private void FollowInstall()
    {
        if (WizardMachines.IsInstalled(_facts, _target, Agent) == true) EnterSubscription();
    }

    private string InstallBusyText()
    {
        if (_installStarted) return Texts.Fill(T.WaitingForInstall, AgentName, Place(_target));

        return _methods is null && Error is null ? Texts.Fill(T.ReadingInstallMethods, AgentName) : "";
    }
}
