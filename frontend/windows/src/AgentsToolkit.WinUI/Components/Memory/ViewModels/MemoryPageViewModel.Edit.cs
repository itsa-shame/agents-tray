using System.Windows.Input;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common.Mvvm;

namespace AgentsToolkit.WinUI.Components.Memory.ViewModels;

/// <summary>
///     The open page's text: shown as Markdown or as it is written, and edited in place. A save names the version the
///     edit started from; a page changed meanwhile stays, the edited text stays too, and the user may save it over the
///     newer version, which the page's versions keep.
/// </summary>
public sealed partial class MemoryPageViewModel
{
    /// <summary>The text is shown as Markdown; false: as it is written. Kept from page to page.</summary>
    public bool IsMarkdown { get; private set; } = true;

    public string ModeText => IsMarkdown ? T.MemoryShowSource : T.MemoryShowMarkdown;

    public bool ShowsMarkdown => ShowsBody && IsMarkdown;

    public bool ShowsSource => ShowsBody && !IsMarkdown;

    public ICommand ToggleModeCommand => _toggleMode ??= new RelayCommand(() =>
    {
        IsMarkdown = !IsMarkdown;
        RaiseText();
    });

    /// <summary>The text is here and may be edited.</summary>
    public bool CanEdit => ShowsBody && _versionId.Length > 0 && _mayEdit;

    /// <summary>A page the store writes itself: a line says why there is no Edit.</summary>
    public bool IsReadOnly => ShowsBody && _versionId.Length > 0 && !_mayEdit;

    public bool IsEditing { get; private set; }

    /// <summary>The edited text as the box holds it (its line ends are its own).</summary>
    public string Draft
    {
        get => _draft;
        set
        {
            if (Set(ref _draft, value ?? "")) Raise(nameof(CanSave));
        }
    }

    /// <summary>There is an edit a close or another page would lose.</summary>
    public bool HasChanges => IsEditing && Lines(Draft) != Body;

    public bool CanSave => HasChanges && !_saving;

    /// <summary>The page was changed since the edit began: Save over is offered.</summary>
    public bool IsConflict { get; private set; }

    /// <summary>While a session's summary is edited: a line says what becomes of the edit when the session goes on.</summary>
    public bool ShowsSessionNote => IsEditing && !IsConflict && Page?.Kind == SessionKind;

    public ICommand EditCommand => _edit ??= new RelayCommand(BeginEdit);

    public ICommand SaveCommand => _save ??= new RelayCommand(() => _ = SaveAsync());

    public ICommand SaveOverCommand => _saveOver ??= new RelayCommand(() => _ = SaveOverAsync());

    public ICommand CancelEditCommand => _cancelEdit ??= new RelayCommand(EndEdit);

    /// <summary>The page has the edited text: the list is read again.</summary>
    public event EventHandler? Saved;

    /// <summary>The store's kind of a session's summary.</summary>
    private const string SessionKind = "session";

    private ICommand? _cancelEdit;
    private string _draft = "";
    private ICommand? _edit;
    private bool _mayEdit;
    private ICommand? _save;
    private ICommand? _saveOver;
    private bool _saving;
    private ICommand? _toggleMode;
    private string _versionId = "";

    /// <summary>The edit dropped, the page's text shown again.</summary>
    public void EndEdit()
    {
        IsEditing = false;
        IsConflict = false;
        Error = null;
        _draft = "";
        RaiseText();
    }

    public async Task SaveAsync()
    {
        if (!CanSave || Page is not { } page) return;

        _saving = true;
        IsConflict = false;
        Error = null;
        RaiseText();
        var text = Lines(Draft);
        try
        {
            var outcome = await actions.SaveMemoryPageAsync(page, _versionId, text);
            _saving = false;
            if (outcome == MemorySaveOutcome.Conflict)
            {
                IsConflict = true;
                Error = T.MemoryEditConflict;
                RaiseText();
                return;
            }

            Body = text;
            Raise(nameof(Body));
            EndEdit();
            Saved?.Invoke(this, EventArgs.Empty);
        }
        catch (BackendException error)
        {
            _saving = false;
            Error = $"{T.ActionError}: {error.Message}";
            RaiseText();
        }
    }

    /// <summary>The edited text over the page's newest version, whatever that is now.</summary>
    private async Task SaveOverAsync()
    {
        if (!IsConflict || Page is not { } page) return;

        try
        {
            _versionId = (await actions.MemoryPageAsync(page)).VersionId;
        }
        catch (BackendException error)
        {
            Error = $"{T.ActionError}: {error.Message}";
            return;
        }

        await SaveAsync();
    }

    private void BeginEdit()
    {
        if (!CanEdit) return;

        _draft = Body;
        IsEditing = true;
        IsConflict = false;
        Error = null;
        RaiseText();
    }

    /// <summary>A text box ends its lines with a carriage return; the store's pages with a line feed.</summary>
    private static string Lines(string text)
    {
        return text.Replace("\r\n", "\n").Replace('\r', '\n');
    }

    private void RaiseText()
    {
        Raise(nameof(ShowsBody));
        Raise(nameof(IsMarkdown));
        Raise(nameof(ModeText));
        Raise(nameof(ShowsMarkdown));
        Raise(nameof(ShowsSource));
        Raise(nameof(CanEdit));
        Raise(nameof(IsReadOnly));
        Raise(nameof(IsEditing));
        Raise(nameof(Draft));
        Raise(nameof(CanSave));
        Raise(nameof(IsConflict));
        Raise(nameof(ShowsSessionNote));
        Raise(nameof(HasVersions));
    }
}
