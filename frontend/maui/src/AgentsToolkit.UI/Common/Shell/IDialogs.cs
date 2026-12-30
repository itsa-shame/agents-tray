namespace AgentsToolkit.UI.Common.Shell;

/// <summary>
///     The app's dialogs (an alert, a confirmation, a choice of actions), asked over a page. MAUI's page dialogs in the
///     app (<see cref="MauiDialogs" />); a test build's engine answers them itself.
/// </summary>
public interface IDialogs
{
    Task AlertAsync(Page page, string title, string message, string cancel);

    Task<bool> ConfirmAsync(Page page, string title, string message, string accept, string cancel);

    /// <summary>The chosen button's text; <paramref name="cancel" /> or null when dismissed.</summary>
    Task<string?> ChooseAsync(Page page, string title, string cancel, string? destruction,
        IReadOnlyList<string> buttons);
}
