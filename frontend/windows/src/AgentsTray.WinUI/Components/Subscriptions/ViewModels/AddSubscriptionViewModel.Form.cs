using System.Windows.Input;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Transfer;
using AgentsTray.WinUI.Components.Settings.ViewModels.Editors;
using AgentsTray.WinUI.Components.Subscriptions.Helpers;
using AgentsTray.WinUI.Components.Subscriptions.Models;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Subscriptions.ViewModels;

/// <summary>
///     The subscription on the chosen machine: a subscription with a folder of its own, what it copies from the agent's
///     master ticked (skills and rules at first), then its sign-in in a terminal (Claude's <c>claude auth login</c>).
///     Codex or Antigravity not signed in there gets the main subscription's sign-in in a terminal first (with the name it gets in
///     the tray, when one is typed: it is "Main" otherwise), then a wait until the scan sees it. A server that is still
///     connecting (right after its setup) is waited for first. A subscription added closes the window; the card shows
///     its tile.
/// </summary>
public sealed partial class AddSubscriptionViewModel
{
    public SubscriptionForm Form
    {
        get => _form;
        private set
        {
            if (!Set(ref _form, value)) return;

            Raise(nameof(ShowFolderForm));
            Raise(nameof(ShowSignIn));
            Raise(nameof(ShowBrowserForm));
            Raise(nameof(ShowAddButton));
            Raise(nameof(AddText));
            Raise(nameof(CloseText));
        }
    }

    /// <summary>Another subscription's form: name and what its folder starts with.</summary>
    public AddFolderEditor Folder { get; }

    public bool ShowFolderForm => Form == SubscriptionForm.Folder;
    public bool ShowSignIn => Form == SubscriptionForm.SignIn;

    /// <summary>The step's Add: the folder's form; Done after it, on the browser profile's.</summary>
    public bool ShowAddButton => Form is SubscriptionForm.Folder or SubscriptionForm.Browser;

    /// <summary>"Codex is not signed in on build box yet: …"</summary>
    public string SignInIntro => Texts.Fill(T.SignInIntro, AgentName, Place(_target));

    /// <summary>
    ///     The name the main subscription gets in the tray before its sign-in starts; empty keeps the one it has
    ///     (<see cref="SignInNameHint" /> on a machine where it was never renamed).
    /// </summary>
    public string SignInName
    {
        get => _signInName;
        set
        {
            if (Set(ref _signInName, value ?? "")) SignInError = null;
        }
    }

    /// <summary>What the name field shows while it is empty: the name a main subscription starts with.</summary>
    public string SignInNameHint => Account.DefaultMainName;

    /// <summary>Why the name was refused (taken, too long); null otherwise.</summary>
    public string? SignInError
    {
        get => _signInError;
        private set
        {
            if (Set(ref _signInError, value)) Raise(nameof(HasSignInError));
        }
    }

    public bool HasSignInError => SignInError is not null;

    /// <summary>The sign-in was seen.</summary>
    public bool SignedIn
    {
        get => _signedIn;
        private set
        {
            if (Set(ref _signedIn, value)) Raise(nameof(DoneText));
        }
    }

    public string DoneText => SignedIn ? Texts.Fill(T.SignedInDone, AgentName, Place(_target)) : "";

    /// <summary>The step's action: Add and sign in; Done on the browser profile's form.</summary>
    public string AddText => Form == SubscriptionForm.Browser ? T.BrowserStepDone : T.CodexAddButton;

    public bool CanAdd => Form switch
    {
        SubscriptionForm.Folder => !Folder.Busy && _seedsRead,
        SubscriptionForm.Browser => !_creatingBrowserProfile,
        _ => false
    };

    public bool CanSignIn => ShowSignIn && !SignedIn;

    public ICommand AddCommand { get; }
    public ICommand SignInCommand { get; }

    /// <summary>What a new subscription takes from the subscriptions ticked as its sources.</summary>
    private static readonly TransferKind[] SourceKinds =
        [TransferKind.Skills, TransferKind.Rules, TransferKind.Servers];

    private SubscriptionForm _form = SubscriptionForm.Waiting;
    private bool _seedsRead;
    private bool _signedIn;
    private string? _signInError;
    private string _signInName = "";
    private bool _signInStarted;

    private void EnterSubscription()
    {
        _seedsRead = false;
        _signInStarted = false;
        SignedIn = false;
        SignInName = "";
        SignInError = null;
        Form = SubscriptionForm.Waiting;
        GoTo(AddSubscriptionStep.Subscription);
        Raise(nameof(SignInIntro));
        FollowForm();
        Refresh();
    }

    /// <summary>The form once the machine can be asked; a sign-in seen; a login made meanwhile elsewhere.</summary>
    private void FollowForm()
    {
        if (!WizardMachines.IsReady(_facts, _target)) return;

        var signedIn = WizardMachines.IsSignedIn(_facts, _target, Agent);
        switch (Form)
        {
            case SubscriptionForm.Waiting when Agent == AgentKind.Claude:
                StartFolderForm();
                break;
            case SubscriptionForm.Waiting when signedIn:
            case SubscriptionForm.SignIn when signedIn && !_signInStarted:
                StartFolderForm();
                break;
            case SubscriptionForm.Waiting:
                Form = SubscriptionForm.SignIn;
                break;
            case SubscriptionForm.SignIn when signedIn:
                SignedIn = true;
                break;
        }
    }

    /// <summary>Another subscription's form, offering what the agent's master there has to copy.</summary>
    private void StartFolderForm()
    {
        _seedsRead = false;
        Folder.Reset(Agent, T, [], _actions.MasterName(_target, Agent));
        Form = SubscriptionForm.Folder;
        _ = LoadSeedsAsync(_target);
    }

    private async Task LoadSeedsAsync(string? machine)
    {
        var seeds = await _actions.SeedChoicesAsync(machine, Agent);
        if (!IsSubscriptionStep || machine != _target || Form != SubscriptionForm.Folder) return;

        Folder.Reset(Agent, T, seeds.Select(item => new SeedChoice(item, T.SeedName(item))).ToList(),
            _actions.MasterName(machine, Agent),
            _actions.SubscriptionsOn(machine).Select(source => (source.Id, SourceText(source))).ToList(),
            machine is null);
        _seedsRead = true;
        RaiseButtons();
    }

    /// <summary>
    ///     What the subscriptions ticked as sources would copy into the new one, a change to a line with its notes
    ///     under it (docs/shared-memory/PLAN.md, T7); null when the backend could not tell.
    /// </summary>
    private async Task<IReadOnlyList<string>?> PreviewSourcesAsync(AgentKind agent, IReadOnlyList<string> sources)
    {
        var machine = _target;
        var answer = await _actions.TransferPreviewAsync(machine, null, agent, sources, SourceKinds);
        if (answer.Report is not { } preview) return null;

        var names = _actions.SubscriptionsOn(machine).ToDictionary(source => source.Id, SourceText);
        return preview.Changes
            .SelectMany(change => T.TransferLines(change, agent, id => names.GetValueOrDefault(id, id), sources.Count > 1))
            .ToList();
    }

    /// <summary>"Work (Codex)".</summary>
    private string SourceText(SubscriptionSource source)
    {
        return Texts.Fill(T.AddSourceName, source.Name, AgentKinds.DisplayName(source.Agent));
    }

    private void Add()
    {
        if (!CanAdd) return;

        if (Form == SubscriptionForm.Browser) FinishBrowserForm();
        else Folder.ConfirmCommand.Execute(null);
    }

    private async Task ConfirmFolderAsync()
    {
        Folder.Busy = true;
        try
        {
            Folder.Error = await _actions.AddFolderAccountAsync(_target, Agent, Folder.Name, Folder.Chosen,
                Folder.ChosenSources, Folder.ConnectMemory);
        }
        finally
        {
            Folder.Busy = false;
        }

        if (Folder.Error is not null) return;

        // This computer's subscription goes on to its browser profile; a server's is done.
        if (_target is null) StartBrowserForm(Folder.Name.Trim());
        else RequestClose();
    }

    /// <summary>The name first (a refusal stops here, shown under the field), then the sign-in's terminal.</summary>
    private async Task SignInAsync()
    {
        if (!CanSignIn) return;

        var machine = _target;
        var name = SignInName.Trim();
        if (name.Length > 0)
        {
            SignInError = await _actions.RenameMainAsync(machine, Agent, name);
            // Refused, or the step was left while the backend saved it.
            if (SignInError is not null || machine != _target || !CanSignIn) return;
        }

        _actions.SignIn(_target, Agent);
        _signInStarted = true;
        Refresh();
    }

    private string FormBusyText()
    {
        if (Form == SubscriptionForm.Waiting)
            return Texts.Fill(T.WaitingForMachine, ServerName(_target ?? ""));

        return _signInStarted && !SignedIn ? T.WaitingForSignIn : "";
    }
}
