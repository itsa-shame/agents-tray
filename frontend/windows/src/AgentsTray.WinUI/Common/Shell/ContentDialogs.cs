using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AgentsTray.WinUI.Common.Shell;

/// <summary>The app's dialogs as WinUI content dialogs over the window that asks.</summary>
public sealed class ContentDialogs : IDialogs
{
    public async Task AlertAsync(XamlRoot root, string title, string message, string cancel)
    {
        await Dialog(root, title, message, cancel).ShowAsync();
    }

    public async Task<bool> ConfirmAsync(XamlRoot root, string title, string message, string accept, string cancel)
    {
        var dialog = Dialog(root, title, message, cancel);
        dialog.PrimaryButtonText = accept;
        dialog.DefaultButton = ContentDialogButton.Primary;
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }

    /// <summary>
    ///     Up to two choices besides cancel: the destructive one (if any) as the primary button, then the first other
    ///     button; the dialogs the app asks never offer more.
    /// </summary>
    public async Task<string?> ChooseAsync(XamlRoot root, string title, string cancel, string? destruction,
        IReadOnlyList<string> buttons, string message = "")
    {
        var choices = (destruction is null ? buttons : [destruction, .. buttons]).Take(2).ToList();
        var dialog = Dialog(root, title, message, cancel);
        if (choices.Count > 0) dialog.PrimaryButtonText = choices[0];
        if (choices.Count > 1) dialog.SecondaryButtonText = choices[1];
        return await dialog.ShowAsync() switch
        {
            ContentDialogResult.Primary => choices[0],
            ContentDialogResult.Secondary => choices[1],
            _ => cancel
        };
    }

    private static ContentDialog Dialog(XamlRoot root, string title, string message, string cancel)
    {
        return new ContentDialog
        {
            XamlRoot = root,
            Title = title,
            Content = message.Length == 0 ? null : new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
            CloseButtonText = cancel,
            DefaultButton = ContentDialogButton.Close
        };
    }
}
