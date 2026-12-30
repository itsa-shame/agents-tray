namespace AgentsToolkit.WinUI.TestEngine.Storage.Models;

/// <summary>
///     One line of the journal (<c>ui-actions.jsonl</c>), also sent to the connected clients as a <c>journal</c>
///     notification. <see cref="Seq" /> and <see cref="Time" /> are given by <see cref="ActionJournal.Append" />.
/// </summary>
/// <param name="Kind">
///     <c>action</c> (a control was used), <c>window</c> (opened / closed), <c>menu</c> (shown / chosen), <c>dialog</c>
///     (asked / answered), <c>picker</c>, <c>hotkey</c>, <c>shell</c> (the tray, the card shown or hidden, a session
///     focused), <c>note</c> (a client's mark).
/// </param>
/// <param name="Target">The control's AutomationId path from its window, segments joined by " > ".</param>
/// <param name="Before">The control's properties before the action, where known.</param>
/// <param name="After">The control's properties after the action, or at the moment of a person's input.</param>
public sealed record JournalEntry(
    JournalOrigin Origin,
    string Kind,
    string? Action = null,
    string? Window = null,
    string? Target = null,
    string? ElementType = null,
    IReadOnlyDictionary<string, object?>? Args = null,
    IReadOnlyDictionary<string, object?>? Before = null,
    IReadOnlyDictionary<string, object?>? After = null)
{
    public long Seq { get; init; }

    public DateTimeOffset Time { get; init; }
}
