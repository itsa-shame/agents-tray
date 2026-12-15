using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace AgentsTray.WinUI.Common.Shell;

/// <summary>
///     The app's dialogs as WinUI content dialogs over the window that asks. A dialog with a choice draws the choices
///     itself, one under another across the dialog's width with their text wrapped, above the dialog's own Cancel: over
///     the card (380 px wide) the content dialog's row of buttons splits that width between them and cuts their labels.
///     An alert keeps the dialog's own single button.
/// </summary>
public sealed class ContentDialogs : IDialogs
{
    /// <summary>The space between the message and the buttons, and between the buttons.</summary>
    private const double ButtonSpacing = 8;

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
        return await AskAsync(root, title, message, [accept], accept, cancel, accept) == accept;
    }

    /// <summary>The destructive choice (if any) first, then the others, then cancel; cancel has the focus.</summary>
    public Task<string?> ChooseAsync(XamlRoot root, string title, string cancel, string? destruction,
        IReadOnlyList<string> buttons, string message = "")
    {
        var choices = destruction is null ? buttons : [destruction, .. buttons];
        return AskAsync(root, title, message, choices, null, cancel, cancel);
    }

    /// <param name="accent">The choice drawn as the main action; null for none.</param>
    /// <param name="focused">The button that has the focus when the dialog opens (Enter takes it): a choice, or cancel.</param>
    /// <returns>The choice clicked; <paramref name="cancel" /> for Cancel, Esc or the dialog closed otherwise.</returns>
    private static async Task<string?> AskAsync(XamlRoot root, string title, string message,
        IReadOnlyList<string> choices, string? accent, string cancel, string focused)
    {
        string? answer = null;
        var dialog = new ContentDialog
        {
            XamlRoot = root,
            Title = title,
            CloseButtonText = cancel,
            DefaultButton = focused == cancel ? ContentDialogButton.Close : ContentDialogButton.None
        };
        var panel = new StackPanel { Spacing = ButtonSpacing };
        if (Message(message) is { } text) panel.Children.Add(text);

        Button? focus = null;
        foreach (var choice in choices)
        {
            var button = ChoiceButton(choice, choice == accent);
            button.Click += (_, _) =>
            {
                answer = choice;
                dialog.Hide();
            };
            panel.Children.Add(button);
            if (choice == focused) focus ??= button;
        }

        dialog.Content = panel;
        dialog.Opened += (_, _) => focus?.Focus(FocusState.Programmatic);
        await dialog.ShowAsync();
        return answer ?? cancel;
    }

    /// <summary>A button across the dialog's width, its text wrapped and centred; the main action in the accent style.</summary>
    private static Button ChoiceButton(string text, bool accent)
    {
        var button = new Button
        {
            Content = new TextBlock
            {
                Text = text,
                TextWrapping = TextWrapping.WrapWholeWords,
                TextAlignment = TextAlignment.Center
            },
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        AutomationProperties.SetName(button, text);
        if (accent && Application.Current.Resources.TryGetValue("AccentButtonStyle", out var style) &&
            style is Style accentStyle)
            button.Style = accentStyle;
        return button;
    }

    private static TextBlock? Message(string message)
    {
        return message.Length == 0
            ? null
            : new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, ButtonSpacing) };
    }
}
