using System.Windows.Input;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Tokens;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Components.Mcp.Helpers;
using AgentsToolkit.WinUI.Components.Mcp.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Mcp.ViewModels;

/// <summary>
///     A token's sheet (docs/mcp-tokens/PLAN.md), opened by "+", ✎ or a double click on its row: its name, what an agent
///     with it may do, whether it brings the skill, and the subscriptions that have it. Add / Done drafts the token (OK / Apply save it, and a new one
///     gets its text then); Cancel drops what was changed here.
/// </summary>
public sealed class TokenSheetViewModel : SheetViewModel
{
    public bool IsNew { get; }

    /// <summary>The name as typed.</summary>
    public string Name
    {
        get => _name;
        set
        {
            if (Set(ref _name, value ?? "")) RaiseForm();
        }
    }

    public bool Open => _allowed.Open;

    /// <summary>Only with <see cref="Open" />: there is no prompt to send without a session.</summary>
    public bool Send => _allowed.Send;

    public bool Headless => _allowed.Headless;

    /// <summary>The subscriptions' agents also get the skill that tells when and how to use the server.</summary>
    public bool Skill
    {
        get => _skill;
        private set => Set(ref _skill, value);
    }

    public IReadOnlyList<TokenSubscriptionRow> SubscriptionRows
    {
        get => _rows;
        private set
        {
            if (!SetList(ref _rows, value)) return;

            Raise(nameof(LeftSubscriptions));
            Raise(nameof(RightSubscriptions));
        }
    }

    /// <summary>The first half of the subscriptions: they stand in two columns.</summary>
    public IReadOnlyList<TokenSubscriptionRow> LeftSubscriptions => _rows.Take((_rows.Count + 1) / 2).ToList();

    public IReadOnlyList<TokenSubscriptionRow> RightSubscriptions => _rows.Skip((_rows.Count + 1) / 2).ToList();

    /// <summary>Why the token cannot be kept as it is; empty while it can, and for a name that is not typed yet.</summary>
    public string Problem => TokensPage.IsTaken(_tokens, _token.Id, Name) ? T.TokenNameTaken
        : _allowed.Any ? "" : T.TokenNothingAllowed;

    public bool HasProblem => Problem.Length > 0;

    public ICommand ToggleOpenCommand { get; }

    public ICommand ToggleSendCommand { get; }

    public ICommand ToggleHeadlessCommand { get; }

    public ICommand ToggleSkillCommand { get; }

    public override string Id => "token";

    public override string Title => IsNew ? T.NewTokenTitle : Texts.Fill(T.EditTokenTitle, _token.Name);

    public override string? PrimaryText => IsNew ? T.ConfigAdd : T.ConfigDone;

    public override string PrimaryId => "token-done";

    public override bool CanPrimary => Name.Trim().Length > 0 && !HasProblem;

    private readonly Action<AgentToken> _keep;
    private readonly IReadOnlyList<AccountRow> _subscriptions;
    private readonly ICommand _toggle;
    private readonly AgentToken _token;
    private readonly AgentTokens _tokens;
    private AgentSessions _allowed;
    private IReadOnlyList<string> _given;
    private string _name;
    private IReadOnlyList<TokenSubscriptionRow> _rows = [];
    private bool _skill;

    /// <param name="token">The token shown: one of <paramref name="tokens" />, or a new one.</param>
    /// <param name="tokens">The tokens the page shows.</param>
    /// <param name="subscriptions">This computer's subscriptions.</param>
    /// <param name="keep">Drafts the token.</param>
    public TokenSheetViewModel(Texts texts, AgentToken token, AgentTokens tokens, IReadOnlyList<AccountRow> subscriptions,
        Action<AgentToken> keep) : base(texts)
    {
        _token = token;
        _tokens = tokens;
        _subscriptions = subscriptions;
        _keep = keep;
        IsNew = tokens.Find(token.Id) is null;
        _name = token.Name;
        _allowed = token.Allowed;
        _given = token.Subscriptions;
        _skill = token.Skill;
        ToggleOpenCommand = new RelayCommand(() => Allow((_allowed with { Open = !_allowed.Open }).Normalized()));
        ToggleSendCommand = new RelayCommand(() => Allow((_allowed with { Send = !_allowed.Send }).Normalized()));
        ToggleHeadlessCommand = new RelayCommand(() => Allow(_allowed with { Headless = !_allowed.Headless }));
        ToggleSkillCommand = new RelayCommand(() => Skill = !Skill);
        _toggle = new RelayCommand<string>(Toggle);
        ShowSubscriptions();
    }

    protected override void Primary()
    {
        _keep(new AgentToken(_token.Id, Name.Trim(), _allowed, _given, Skill));
        Close();
    }

    protected override void OnTexts()
    {
        ShowSubscriptions();
        Raise(nameof(Problem));
    }

    private void Allow(AgentSessions allowed)
    {
        _allowed = allowed;
        Raise(nameof(Open));
        Raise(nameof(Send));
        Raise(nameof(Headless));
        RaiseForm();
    }

    private void Toggle(string id)
    {
        _given = _given.Contains(id, StringComparer.Ordinal) ? _given.Where(given => given != id).ToList() : [.. _given, id];
        ShowSubscriptions();
    }

    private void ShowSubscriptions()
    {
        SubscriptionRows = _subscriptions.Select(tile => new TokenSubscriptionRow(tile.Id, TokensPage.NameOf(tile),
            _tokens.For(tile.Id) is { } other && other.Id != _token.Id ? Texts.Fill(T.TokenTakenFrom, other.Name) : "",
            _given.Contains(tile.Id, StringComparer.Ordinal), _toggle)).ToList();
    }

    private void RaiseForm()
    {
        Raise(nameof(Problem));
        Raise(nameof(HasProblem));
        RaiseFrame();
    }
}
