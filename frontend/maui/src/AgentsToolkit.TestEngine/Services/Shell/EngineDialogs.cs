using AgentsToolkit.TestEngine.Storage;
using AgentsToolkit.TestEngine.Storage.Models;
using AgentsToolkit.UI.Common.Shell;

namespace AgentsToolkit.TestEngine.Services.Shell;

/// <summary>
///     The app's dialogs journaled, and while the engine drives (no <c>--ui-test-native</c>) answered by the client
///     (<c>dialog.answer</c> with a button's text) instead of shown: a native dialog would wait for a person.
/// </summary>
public sealed class EngineDialogs(IDialogs inner, ActionJournal journal, bool native) : IDialogs
{
    public PendingAnswers<string?> Answers { get; } = new();

    public async Task AlertAsync(Page page, string title, string message, string cancel)
    {
        await AskAsync("alert", title, message, [cancel], async () =>
        {
            await inner.AlertAsync(page, title, message, cancel);
            return cancel;
        });
    }

    public async Task<bool> ConfirmAsync(Page page, string title, string message, string accept, string cancel)
    {
        var answer = await AskAsync("confirm", title, message, [accept, cancel],
            async () => await inner.ConfirmAsync(page, title, message, accept, cancel) ? accept : cancel);
        return answer == accept;
    }

    public Task<string?> ChooseAsync(Page page, string title, string cancel, string? destruction,
        IReadOnlyList<string> buttons)
    {
        var choices = new List<string>(buttons);
        if (destruction is not null) choices.Add(destruction);
        choices.Add(cancel);
        return AskAsync("choose", title, "", choices,
            () => inner.ChooseAsync(page, title, cancel, destruction, buttons));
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
