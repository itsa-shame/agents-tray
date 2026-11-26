namespace AgentsTray.UI.Controls;

/// <summary>Puts the caret in a text box as soon as it is shown (an inline editor opening), its text selected.</summary>
public sealed class FocusOnShowBehavior : Behavior<Entry>
{
    protected override void OnAttachedTo(Entry entry)
    {
        base.OnAttachedTo(entry);
        entry.Loaded += OnShown;
        entry.PropertyChanged += OnPropertyChanged;
    }

    protected override void OnDetachingFrom(Entry entry)
    {
        entry.Loaded -= OnShown;
        entry.PropertyChanged -= OnPropertyChanged;
        base.OnDetachingFrom(entry);
    }

    private void OnPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(VisualElement.IsVisible))
        {
            OnShown(sender, EventArgs.Empty);
        }
    }

    private static void OnShown(object? sender, EventArgs e)
    {
        if (sender is not Entry { IsVisible: true } entry || !IsShownUp(entry))
        {
            return;
        }

        entry.Dispatcher.Dispatch(() =>
        {
            entry.Focus();
            entry.CursorPosition = 0;
            entry.SelectionLength = entry.Text?.Length ?? 0;
        });
    }

    /// <summary>Every ancestor is visible too: a hidden editor must not take the focus.</summary>
    private static bool IsShownUp(Element element)
    {
        for (var current = element; current is not null; current = current.Parent)
        {
            if (current is VisualElement { IsVisible: false })
            {
                return false;
            }
        }

        return true;
    }
}
