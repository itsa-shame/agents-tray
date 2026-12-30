using AgentsToolkit.WinUI.Common.Shell;
using AgentsToolkit.WinUI.TestEngine.Storage;
using AgentsToolkit.WinUI.TestEngine.Storage.Models;
using Microsoft.UI.Xaml;

namespace AgentsToolkit.WinUI.TestEngine.Services.Shell;

/// <summary>
///     The app's dialogs journaled, and while the engine drives (no <c>--ui-test-native</c>) answered by the client
///     (<c>dialog.answer</c> with a button's text) instead of shown: a dialog would wait for a person.
/// </summary>
public sealed class EngineDialogs(IDialogs inner, ActionJournal journal, bool native) : IDialogs
{
    public PendingAnswers<string?> Answers { get; } = new();

    public async Task AlertAsync(XamlRoot root, string title, string message, string cancel)
    {
        await AskAsync("alert", title, message, [cancel], async () =>
        {
            await inner.AlertAsync(root, title, message, cancel);
            return cancel;
        });
    }

    public async Task<bool> ConfirmAsync(XamlRoot root, string title, string message, string accept, string cancel)
    {
        var answer = await AskAsync("confirm", title, message, [accept, cancel],
            async () => await inner.ConfirmAsync(root, title, message, accept, cancel) ? accept : cancel);
        return answer == accept;
    }

    /// <summary>Answered with an option's text (it is picked and the action taken) or with cancel's.</summary>
    public Task<string?> ChooseAsync(XamlRoot root, string title, string accept, string cancel,
        IReadOnlyList<string> choices, string message = "")
    {
        return AskAsync("choose", title, message, [.. choices, cancel],
            () => inner.ChooseAsync(root, title, accept, cancel, choices, message));
    }

    private async Task<string?> AskAsync(string kind, string title, string message, IReadOnlyList<string> buttons,
        Func<Task<string?>> show)
    {
        var about = new Dictionary<string, object?>
            { ["dialog"] = kind, ["title"] = title, ["message"] = message, ["buttons"] = buttons };
        journal.Append(new JournalEntry(JournalOrigin.App, "dialog", "asked", Args: about));
        var answer = native ? await show() : await Answers.RequestAsync(about);
        journal.Append(new JournalEntry(native ? JournalOrigin.User : JournalOrigin.Engine, "dialog", "answered",
            Args: new Dictionary<string, object?> { ["dialog"] = kind, ["title"] = title, ["button"] = answer }));
        return answer;
    }
}
