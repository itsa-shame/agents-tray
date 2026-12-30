using System.Text;

namespace AgentsToolkit.Cli.Runner.Typing;

/// <summary>
///     A prompt as one bracketed paste: an agent takes its line breaks as text, not as Enter. The text comes from another
///     agent, so every control character but line breaks and tabs is dropped: an escape sequence inside it could end the
///     paste early, and what follows would then be keys, Enter among them.
/// </summary>
internal static class PromptPaste
{
    private const string Start = "\u001b[200~";
    private const string End = "\u001b[201~";

    /// <summary>The paste, without the text's empty lines around it; null when the text has nothing to show.</summary>
    public static string? Of(string text)
    {
        var clean = new StringBuilder(text.Length);
        foreach (var c in text.ReplaceLineEndings("\n"))
            if (!char.IsControl(c) || c is '\n' or '\t')
                clean.Append(c);

        var body = clean.ToString().TrimEnd().TrimStart('\n');
        return body.Length == 0 ? null : Start + body.Replace('\n', '\r') + End;
    }
}
