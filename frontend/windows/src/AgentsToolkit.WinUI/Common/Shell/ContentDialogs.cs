using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     The app's dialogs as WinUI content dialogs over the window that asks, in the dialog's own row of buttons: the
///     action in the accent colour, then Cancel. Their labels are short, so two fit over the card (380 px wide). A choice
///     (what to do with a folder) is not a row of long buttons but options above that row, the safe one picked.
/// </summary>
public sealed class ContentDialogs : IDialogs
{
    /// <summary>The space between the message and the options, and between the options.</summary>
    private const double OptionSpacing = 8;

    public async Task AlertAsync(XamlRoot root, string title, string message, string cancel)
    {
        await new ContentDialog
        {
            XamlRoot = root,
            Title = title,
            Content = Message(message),
            CloseButtonText = cancel,
            DefaultButton = ContentDialogButton.Close
        }.ShowAsync();
    }

    public async Task<bool> ConfirmAsync(XamlRoot root, string title, string message, string accept, string cancel)
    {
        return await Dialog(root, title, Message(message), accept, cancel).ShowAsync() == ContentDialogResult.Primary;
    }

    public async Task<string?> ChooseAsync(XamlRoot root, string title, string accept, string cancel,
        IReadOnlyList<string> choices, string message = "")
    {
        var panel = new StackPanel { Spacing = OptionSpacing };
        if (Message(message) is { } text) panel.Children.Add(text);

        var group = "choice-" + Guid.NewGuid().ToString("N");
        var options = choices.Select((choice, index) => Option(choice, group, index == 0)).ToList();
        foreach (var option in options) panel.Children.Add(option);

        if (await Dialog(root, title, panel, accept, cancel).ShowAsync() != ContentDialogResult.Primary) return cancel;

        var picked = options.FindIndex(option => option.IsChecked == true);
        return picked >= 0 ? choices[picked] : cancel;
    }

    private static ContentDialog Dialog(XamlRoot root, string title, object? content, string accept, string cancel)
    {
        return new ContentDialog
        {
            XamlRoot = root,
            Title = title,
            Content = content,
            PrimaryButtonText = accept,
            CloseButtonText = cancel,
            DefaultButton = ContentDialogButton.Primary
        };
    }

    /// <summary>An option of a choice: its text wrapped, never cut.</summary>
    private static RadioButton Option(string text, string group, bool picked)
    {
        var option = new RadioButton
        {
            Content = new TextBlock { Text = text, TextWrapping = TextWrapping.WrapWholeWords },
            GroupName = group,
            IsChecked = picked
        };
        AutomationProperties.SetName(option, text);
        return option;
    }

    private static TextBlock? Message(string message)
    {
        return message.Length == 0 ? null : new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap };
    }
}
