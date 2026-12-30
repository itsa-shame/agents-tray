using Microsoft.UI.Xaml;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     The app's dialogs (an alert, a confirmation, a choice of how to do an action), shown over a window's content
///     (<see cref="ContentDialogs" />); a test build's engine answers them itself.
/// </summary>
public interface IDialogs
{
    Task AlertAsync(XamlRoot root, string title, string message, string cancel);

    Task<bool> ConfirmAsync(XamlRoot root, string title, string message, string accept, string cancel);

    /// <summary>
    ///     An action with options of how (keep or delete a folder): the option picked when <paramref name="accept" /> is
    ///     clicked; <paramref name="cancel" /> or null when dismissed.
    /// </summary>
    /// <param name="choices">The options, the safe one first: it is picked when the dialog opens.</param>
    /// <param name="message">What the choice is about, under the title; empty for none.</param>
    Task<string?> ChooseAsync(XamlRoot root, string title, string accept, string cancel, IReadOnlyList<string> choices,
        string message = "");
}
