using System.Windows.Input;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.WinUI.Components.Settings.ViewModels.Editors;
using AgentsTray.WinUI.Components.Subscriptions.Helpers;
using AgentsTray.WinUI.Components.Subscriptions.Models;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Subscriptions.ViewModels;

/// <summary>
///     The subscription on the chosen machine: a subscription with a folder of its own, what it copies from the agent's
///     master ticked (skills and rules at first), then its sign-in in a terminal (Claude's <c>claude auth login</c>);
///     for Claude also, by a link, a setup token instead (Get a token… runs <c>claude setup-token</c> there). Codex or
///     Antigravity not signed in there gets the main subscription's sign-in in a terminal first (with the name it gets in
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

            Raise(nameof(ShowTokenForm));
            Raise(nameof(CanUseFolder));
            Raise(nameof(ShowFolderForm));
            Raise(nameof(ShowSignIn));
            Raise(nameof(ShowAddButton));
            Raise(nameof(AddText));
        }
    }

    /// <summary>Claude's form: name and setup token.</summary>
    public AddSubscriptionEditor Token { get; }

    /// <summary>Another Codex or Antigravity subscription's form: name and what its folder starts with.</summary>
    public AddFolderEditor Folder { get; }

    public bool ShowTokenForm => Form == SubscriptionForm.Token;
    public bool ShowFolderForm => Form == SubscriptionForm.Folder;
    public bool ShowSignIn => Form == SubscriptionForm.SignIn;

    /// <summary>The step's Add: Claude's form, or another folder's.</summary>
    public bool ShowAddButton => Form is SubscriptionForm.Token or SubscriptionForm.Folder;

    /// <summary>Under Claude's form on a server: the token's terminal runs there, the subscription is the server's.</summary>
    public string TokenNote => _target is null ? "" : Texts.Fill(T.TokenOnServerNote, Place(_target));

    public bool HasTokenNote => TokenNote.Length > 0;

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

    /// <summary>The step's action: Add (Claude), Add and sign in (another folder).</summary>
    public string AddText => Form == SubscriptionForm.Folder ? T.CodexAddButton : T.AddButton;

    public bool CanAdd => Form switch
    {
        SubscriptionForm.Token => !Token.Busy,
        SubscriptionForm.Folder => !Folder.Busy && _seedsRead,
        _ => false
    };

    public bool CanSignIn => ShowSignIn && !SignedIn;

    /// <summary>Claude's token form: the way back to a folder with its own sign-in.</summary>
    public bool CanUseFolder => ShowTokenForm;

    public ICommand AddCommand { get; }
    public ICommand SignInCommand { get; }

    /// <summary>Claude: a setup-token subscription instead of a folder.</summary>
    public ICommand UseTokenCommand { get; }

    /// <summary>Claude: a folder with its own sign-in instead of a setup token.</summary>
    public ICommand UseFolderCommand { get; }

    private SubscriptionForm _form = SubscriptionForm.Waiting;
    private bool _seedsRead;
    private bool _signedIn;
    private string? _signInError;
    private string _signInName = "";
    private bool _signInStarted;

    private void EnterSubscription()
    {
        Token.Reset();
        _seedsRead = false;
        _signInStarted = false;
        SignedIn = false;
        SignInName = "";
        SignInError = null;
        Form = SubscriptionForm.Waiting;
        GoTo(AddSubscriptionStep.Subscription);
        Raise(nameof(TokenNote));
        Raise(nameof(HasTokenNote));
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
            _actions.MasterName(machine, Agent));
        _seedsRead = true;
        RaiseButtons();
    }

    /// <summary>Claude's form for a setup token in place of the folder's.</summary>
    private void UseToken()
    {
        if (Form != SubscriptionForm.Folder || Agent != AgentKind.Claude) return;

        Token.Reset();
        Form = SubscriptionForm.Token;
        Raise(nameof(CanUseFolder));
        RaiseButtons();
    }

    /// <summary>Back from Claude's token form to the folder's.</summary>
    private void UseFolder()
    {
        if (Form != SubscriptionForm.Token) return;

        StartFolderForm();
        Raise(nameof(CanUseFolder));
        RaiseButtons();
    }

    private void Add()
    {
        if (!CanAdd) return;

        if (Form == SubscriptionForm.Token)
            Token.ConfirmCommand.Execute(null);
        else
            Folder.ConfirmCommand.Execute(null);
    }

    private async Task ConfirmTokenAsync()
    {
        Token.Busy = true;
        try
        {
            Token.Error = await _actions.AddAccountAsync(_target, Token.Name, Token.Token);
        }
        finally
        {
            Token.Busy = false;
        }

        if (Token.Error is not null) return;

        Token.Reset();
        RequestClose();
    }

    private async Task ConfirmFolderAsync()
    {
        Folder.Busy = true;
        try
        {
            Folder.Error = await _actions.AddFolderAccountAsync(_target, Agent, Folder.Name, Folder.Chosen);
        }
        finally
        {
            Folder.Busy = false;
        }

        if (Folder.Error is null) RequestClose();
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
