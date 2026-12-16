namespace AgentsTray.Core.Services.Subscriptions.Transfer.Formats;

/// <summary>
///     A block a program keeps in a text file a person writes too (the instructions): the lines from a marker line to
///     its closing marker line. The rest of the file is never changed by an edit of the block.
/// </summary>
/// <param name="Begin">The block's first line.</param>
/// <param name="End">The block's last line.</param>
public sealed record MarkedBlock(string Begin, string End)
{
    /// <summary>The lines between the markers; null when the text has no such block.</summary>
    public string? Inner(string text)
    {
        return Find(text) is { } found ? text[(found.Start + Begin.Length)..found.Closing].Trim('\r', '\n') : null;
    }

    /// <summary>The text without the block and without the empty lines it leaves behind at the end.</summary>
    public string Without(string text)
    {
        if (Find(text) is not { } found) return text;

        var before = text[..found.Start];
        var after = text[found.After..];
        if (after.Trim().Length > 0) return before + after.TrimStart('\r', '\n');

        var kept = before.TrimEnd('\r', '\n');
        return kept.Length > 0 ? kept + "\n" : "";
    }

    /// <summary>
    ///     The text with the block (its markers around <paramref name="inner" />) in place of the one there, else after
    ///     the rest with an empty line between.
    /// </summary>
    public string With(string? text, string inner)
    {
        var block = $"{Begin}\n{inner.Trim('\r', '\n')}\n{End}\n";
        if (string.IsNullOrEmpty(text)) return block;

        if (Find(text) is { } found) return text[..found.Start] + block + text[found.After..];

        var separator = text.EndsWith("\n\n", StringComparison.Ordinal) ? "" : text.EndsWith('\n') ? "\n" : "\n\n";
        return text + separator + block;
    }

    /// <summary>Where the block starts, where its closing marker starts, and where the text after its last line goes on.</summary>
    private (int Start, int Closing, int After)? Find(string text)
    {
        var start = text.IndexOf(Begin, StringComparison.Ordinal);
        var closing = start < 0 ? -1 : text.IndexOf(End, start + Begin.Length, StringComparison.Ordinal);
        if (closing < 0) return null;

        var after = closing + End.Length;
        if (after < text.Length && text[after] == '\r') after++;
        if (after < text.Length && text[after] == '\n') after++;
        return (start, closing, after);
    }
}
