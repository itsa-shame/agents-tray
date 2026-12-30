using AgentsToolkit.WinUI.Common;

namespace AgentsToolkit.WinUI.Components.Toolkit.ViewModels;

/// <summary>A conflict in the sheet: what it is about, its variants, and the chosen one's text.</summary>
public sealed class ToolkitConflictRow : ObservableObject
{
    public string Id { get; }

    /// <summary>"skill review", or "Main (Claude) lost 7 entries at once".</summary>
    public string Title { get; }

    public IReadOnlyList<ToolkitVariantRow> Variants { get; set; } = [];

    /// <summary>The chosen variant's text; empty before a choice and for a removal.</summary>
    public string ChosenText => Chosen?.Body ?? "";

    public bool HasChosenText => ChosenText.Length > 0;

    public ToolkitVariantRow? Chosen => Variants.FirstOrDefault(variant => variant.IsChecked);

    /// <summary><c>toolkit-conflict:&lt;id&gt;</c>.</summary>
    public string AutomationId => $"toolkit-conflict:{Id}";

    public ToolkitConflictRow(string id, string title)
    {
        Id = id;
        Title = title;
    }

    public void Choose(ToolkitVariantRow row)
    {
        foreach (var variant in Variants) variant.IsChecked = ReferenceEquals(variant, row);
        Raise(nameof(ChosenText));
        Raise(nameof(HasChosenText));
    }
}
