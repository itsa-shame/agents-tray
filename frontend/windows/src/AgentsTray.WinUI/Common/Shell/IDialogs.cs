using Microsoft.UI.Xaml;

namespace AgentsTray.WinUI.Common.Shell;

/// <summary>
///     The app's dialogs (an alert, a confirmation, a choice of actions), shown over a window's content
///     (<see cref="ContentDialogs" />); a test build's engine answers them itself.
/// </summary>
public interface IDialogs
{
    Task AlertAsync(XamlRoot root, string title, string message, string cancel);

    Task<bool> ConfirmAsync(XamlRoot root, string title, string message, string accept, string cancel);

    /// <summary>The chosen button's text; <paramref name="cancel" /> or null when dismissed.</summary>
    /// <param name="message">What the choice is about, under the title; empty for none.</param>
    Task<string?> ChooseAsync(XamlRoot root, string title, string cancel, string? destruction,
        IReadOnlyList<string> buttons, string message = "");
}
