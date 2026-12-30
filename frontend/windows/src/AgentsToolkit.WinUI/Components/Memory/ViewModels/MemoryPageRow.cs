using System.Windows.Input;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Components.Memory.Helpers;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Memory.ViewModels;

/// <summary>A page in the memory browser's list: its title, project and kind, when and by whom it was last changed.</summary>
public sealed class MemoryPageRow : ObservableObject
{
    public MemoryPageInfo Page { get; }

    public string Title => Page.Title;

    /// <summary>"acme-site · fact".</summary>
    public string Place { get; }

    /// <summary>"changed 25.12.2026 20:53 · Claude · Work"; "added …" for a page never changed since.</summary>
    public string Written { get; }

    /// <summary>The text around a search's match.</summary>
    public string Snippet => Page.Snippet ?? "";

    public bool HasSnippet => Snippet.Length > 0;

    public bool IsSelected
    {
        get => _isSelected;
        set => Set(ref _isSelected, value);
    }

    /// <summary><c>memory-page:&lt;project&gt;/&lt;path&gt;</c>.</summary>
    public string AutomationId => $"memory-page:{Page.Project}/{Page.Path}";

    public ICommand SelectCommand { get; }

    private bool _isSelected;

    public MemoryPageRow(Texts t, MemoryPageInfo page, Func<MemoryWriter, string> writerName, Action<MemoryPageRow> select)
    {
        Page = page;
        Place = $"{MemoryWords.Project(t, page.Project)} · {MemoryWords.Kind(t, page.Kind)}";
        Written = Texts.Fill(page.Versions > 1 ? t.MemoryRowChanged : t.MemoryRowAdded,
            MemoryWords.WhenAndWho(page.Changed, writerName(page.ChangedBy)));
        SelectCommand = new RelayCommand(() => select(this));
    }

    /// <summary>Whether it is the row of the same page (another reading of it).</summary>
    public bool IsOf(MemoryPageInfo? page)
    {
        return page is not null && page.IsSamePage(Page);
    }
}
