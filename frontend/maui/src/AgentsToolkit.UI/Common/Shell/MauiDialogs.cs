namespace AgentsToolkit.UI.Common.Shell;

/// <summary>The app's dialogs as MAUI's page dialogs.</summary>
public sealed class MauiDialogs : IDialogs
{
    public Task AlertAsync(Page page, string title, string message, string cancel)
    {
        return page.DisplayAlertAsync(title, message, cancel);
    }

    public Task<bool> ConfirmAsync(Page page, string title, string message, string accept, string cancel)
    {
        return page.DisplayAlertAsync(title, message, accept, cancel);
    }

    public async Task<string?> ChooseAsync(Page page, string title, string cancel, string? destruction,
        IReadOnlyList<string> buttons)
    {
        return await page.DisplayActionSheetAsync(title, cancel, destruction, [.. buttons]);
    }
}
