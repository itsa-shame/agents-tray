using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Components.Memory.Helpers;
using AgentsToolkit.WinUI.Components.Memory.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Memory.ViewModels;

/// <summary>
///     The page open in the memory browser (docs/memory-browser/PLAN.md): where it is, when and by whom it was added and
///     last changed, the session it came from, and its text; for a page with more versions than one, their list, where a
///     version shows what it changed instead of the text.
/// </summary>
public sealed partial class MemoryPageViewModel(IMemoryBrowserActions actions, Texts texts) : ObservableObject
{
    public Texts T
    {
        get => _texts;
        private set => Set(ref _texts, value);
    }

    public MemoryPageInfo? Page { get; private set; }

    public bool HasPage => Page is not null;

    /// <summary>Nothing is chosen yet: a line says what to do.</summary>
    public bool IsNone => Page is null;

    public string Title => Page?.Title ?? "";

    public string ProjectText => Page is { } page ? MemoryWords.Project(T, page.Project) : "";

    public string KindText => Page is { } page ? MemoryWords.Kind(T, page.Kind) : "";

    public string PathText => Page?.Path ?? "";

    public string AddedText => Page is { } page
        ? MemoryWords.WhenAndWho(page.Added, actions.MemoryWriterName(page.AddedBy))
        : "";

    /// <summary>Empty for a page never changed since it was added.</summary>
    public string ChangedText => Page is { Versions: > 1 } page
        ? MemoryWords.WhenAndWho(page.Changed, actions.MemoryWriterName(page.ChangedBy))
        : "";

    public bool IsChanged => ChangedText.Length > 0;

    /// <summary>The session of the agent that wrote it last, else of the one that added it.</summary>
    public string SessionText => Page?.ChangedBy.SessionId ?? Page?.AddedBy.SessionId ?? "";

    public bool HasSession => SessionText.Length > 0;

    /// <summary>The page's present text.</summary>
    public string Body { get; private set; } = "";

    public IReadOnlyList<MemoryVersionRow> Versions { get; private set; } = [];

    /// <summary>Not while the text is edited: a version would take its place.</summary>
    public bool HasVersions => Versions.Count > 0 && !IsEditing;

    /// <summary>What the chosen version changed.</summary>
    public IReadOnlyList<MemoryDiffRow> Diff { get; private set; } = [];

    public bool ShowsBody => HasPage && _version is null && !IsEditing;

    public bool ShowsDiff => HasPage && _version is not null;

    /// <summary>The first version, or one that wrote the same text: there is no line to show.</summary>
    public bool IsDiffEmpty => ShowsDiff && _diffRead && Diff.Count == 0;

    public string? Error
    {
        get => _error;
        private set
        {
            if (Set(ref _error, value)) Raise(nameof(HasError));
        }
    }

    public bool HasError => Error is not null;

    /// <summary>Another page is shown: the view scrolls its text back to the top.</summary>
    public event EventHandler? PageChanged;

    private bool _diffRead;
    private string? _error;
    private Texts _texts = texts;
    private int _ticket;
    private string? _version;

    /// <summary>Opens the page: its facts at once, its text and versions when they are read.</summary>
    public async Task ShowAsync(MemoryPageInfo page)
    {
        var ticket = Begin(page);
        try
        {
            var text = await actions.MemoryPageAsync(page);
            if (ticket == _ticket) ShowText(text);
        }
        catch (BackendException error)
        {
            if (ticket == _ticket) Error = $"{T.ActionError}: {error.Message}";
        }
    }

    /// <summary>The page's facts, its text not read yet.</summary>
    /// <returns>The ticket the text's answer must still hold.</returns>
    public int Begin(MemoryPageInfo page)
    {
        Page = page;
        _version = null;
        _versionId = "";
        IsEditing = false;
        IsConflict = false;
        Body = "";
        Versions = [];
        Diff = [];
        Error = null;
        RaisePage();
        PageChanged?.Invoke(this, EventArgs.Empty);
        return ++_ticket;
    }

    /// <summary>The text and versions as <c>memory.page</c> gave them.</summary>
    public void ShowText(MemoryPageText text)
    {
        Body = text.Body;
        _versionId = text.VersionId;
        _mayEdit = text.CanEdit;
        // One version: there is nothing to compare, and the facts above say who wrote it.
        Versions = text.Versions.Count < 2
            ? []
            :
            [
                new MemoryVersionRow(null, T.MemoryVersionNow, Select) { IsSelected = true },
                .. text.Versions.Select(version => new MemoryVersionRow(version.Id,
                    MemoryWords.WhenAndWho(version.Time, actions.MemoryWriterName(version.Writer)), Select))
            ];
        Raise(nameof(Body));
        Raise(nameof(Versions));
        RaiseText();
    }

    public void ShowTexts(Texts now)
    {
        T = now;
        RaisePage();
    }

    private void Select(MemoryVersionRow chosen)
    {
        foreach (var row in Versions) row.IsSelected = ReferenceEquals(row, chosen);
        _ = ShowVersionAsync(chosen.VersionId);
    }

    /// <summary>What the version changed; null: the page's text again.</summary>
    private async Task ShowVersionAsync(string? versionId)
    {
        if (Page is not { } page) return;

        var ticket = ++_ticket;
        _version = versionId;
        _diffRead = false;
        Diff = [];
        Error = null;
        RaiseDiff();
        if (versionId is null) return;

        try
        {
            var lines = await actions.MemoryPageDiffAsync(page, versionId);
            if (ticket != _ticket) return;

            Diff = lines.Select(line => new MemoryDiffRow(line)).ToList();
            _diffRead = true;
            RaiseDiff();
        }
        catch (BackendException error)
        {
            if (ticket == _ticket) Error = $"{T.ActionError}: {error.Message}";
        }
    }

    private void RaisePage()
    {
        Raise(nameof(Page));
        Raise(nameof(HasPage));
        Raise(nameof(IsNone));
        Raise(nameof(Title));
        Raise(nameof(ProjectText));
        Raise(nameof(KindText));
        Raise(nameof(PathText));
        Raise(nameof(AddedText));
        Raise(nameof(ChangedText));
        Raise(nameof(IsChanged));
        Raise(nameof(SessionText));
        Raise(nameof(HasSession));
        Raise(nameof(Body));
        Raise(nameof(Versions));
        Raise(nameof(HasVersions));
        RaiseDiff();
    }

    private void RaiseDiff()
    {
        Raise(nameof(Diff));
        RaiseText();
        Raise(nameof(ShowsDiff));
        Raise(nameof(IsDiffEmpty));
    }
}
