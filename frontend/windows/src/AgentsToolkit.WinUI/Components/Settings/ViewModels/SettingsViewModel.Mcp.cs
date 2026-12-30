using System.Windows.Input;
using AgentsToolkit.Domain.Config.Tokens;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Components.Mcp.Helpers;
using AgentsToolkit.WinUI.Components.Mcp.Models;
using AgentsToolkit.WinUI.Components.Mcp.ViewModels;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels;

/// <summary>
///     Agents › MCP server: the tokens that say what agents may do with other agents through the tray's own MCP server
///     (docs/mcp-tokens/PLAN.md). They are drafted like the other pages; a saved one can be copied.
/// </summary>
public sealed partial class SettingsViewModel
{
    private ICommand? _addToken;
    private ICommand? _copyToken;
    private ICommand? _copyTokenEntry;
    private ICommand? _editToken;
    private ICommand? _editTokenRow;
    private ICommand? _removeToken;
    private ICommand? _selectToken;
    private string? _selectedToken;
    private string _tokenNote = "";
    private IReadOnlyList<TokenRow> _tokenRows = [];

    public IReadOnlyList<TokenRow> TokenRows
    {
        get => _tokenRows;
        private set => SetList(ref _tokenRows, value);
    }

    public bool HasNoTokens => ShownTokens.IsEmpty;

    public bool CanEditToken => SelectedToken is not null;

    /// <summary>A token has a text to copy once it is saved.</summary>
    public bool CanCopyToken => SelectedToken is { } token && _config?.AgentTokens.Find(token.Id) is not null;

    /// <summary>What became of the last copy, until another token is selected or one is changed.</summary>
    public string TokenNote
    {
        get => _tokenNote;
        private set => Set(ref _tokenNote, value);
    }

    public ICommand AddTokenCommand => _addToken ??= new RelayCommand(() =>
        OpenTokenSheet(TokensPage.New(ShownTokens, T)));

    public ICommand EditTokenCommand => _editToken ??= new RelayCommand(() =>
    {
        if (SelectedToken is { } token) OpenTokenSheet(token);
    });

    public ICommand RemoveTokenCommand => _removeToken ??= new RelayCommand(() =>
    {
        if (SelectedToken is { } token) ChangeTokens(ShownTokens.Without(token.Id));
    });

    public ICommand CopyTokenCommand => _copyToken ??= new RelayCommand(() => _ = CopyTokenAsync(false));

    /// <summary>The whole entry as JSON, for another program's MCP settings.</summary>
    public ICommand CopyTokenEntryCommand => _copyTokenEntry ??= new RelayCommand(() => _ = CopyTokenAsync(true));

    private ICommand SelectTokenCommand => _selectToken ??= new RelayCommand<string>(id =>
    {
        _selectedToken = id;
        TokenNote = "";
        ShowMcp();
    });

    private ICommand EditTokenRowCommand => _editTokenRow ??= new RelayCommand<string>(id =>
    {
        _selectedToken = id;
        ShowMcp();
        if (SelectedToken is { } token) OpenTokenSheet(token);
    });

    private AgentTokens ShownTokens => _draft.AgentTokens ?? _config?.AgentTokens ?? AgentTokens.None;

    private AgentToken? SelectedToken => ShownTokens.Find(_selectedToken);

    private void OpenTokenSheet(AgentToken token)
    {
        OpenSheet(new TokenSheetViewModel(T, token, ShownTokens, TokensPage.Local(_tiles), kept =>
        {
            _selectedToken = kept.Id;
            ChangeTokens(ShownTokens.With(kept));
        }));
    }

    private void ChangeTokens(AgentTokens tokens)
    {
        TokenNote = "";
        Change(draft => draft with { AgentTokens = tokens });
    }

    private async Task CopyTokenAsync(bool entry)
    {
        if (!CanCopyToken) return;

        TokenNote = await _actions.CopyTokenAsync(_selectedToken!, entry) ? T.TokenCopied : T.TokenNotCopied;
    }

    private void ShowMcp()
    {
        TokenRows = TokensPage.Rows(ShownTokens, _selectedToken, _tiles, T, SelectTokenCommand, EditTokenRowCommand);
        Raise(nameof(HasNoTokens));
        Raise(nameof(CanEditToken));
        Raise(nameof(CanCopyToken));
    }
}
