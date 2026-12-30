using System.Text.RegularExpressions;

namespace AgentsToolkit.Cli.Runner.Typing;

/// <summary>
///     Looks for a pasted prompt on the console's screen: its beginning, its end (an input taller than its window shows
///     that) or the agent's placeholder for a long paste, each more often than before the paste (a resumed session may
///     show the same text above). Only letters and digits are compared, so wrapped rows, borders and marks between them
///     do not matter.
/// </summary>
internal sealed partial class PromptOnScreen
{
    /// <summary>How many letters and digits of the prompt's beginning and end are looked for.</summary>
    private const int SampleLength = 24;

    private readonly string _head;
    private readonly string _tail;
    private readonly (int Head, int Tail, int Placeholders) _before;

    /// <param name="before">The screen before the paste.</param>
    public PromptOnScreen(string text, string before)
    {
        var letters = Letters(text);
        _head = letters[..Math.Min(SampleLength, letters.Length)];
        _tail = letters[^Math.Min(SampleLength, letters.Length)..];
        _before = Count(before);
    }

    public PromptSight Look(string screen)
    {
        var now = Count(screen);
        if (now.Head > _before.Head || now.Tail > _before.Tail) return PromptSight.Shown;

        return now.Placeholders > _before.Placeholders ? PromptSight.Folded : PromptSight.None;
    }

    private (int Head, int Tail, int Placeholders) Count(string screen)
    {
        var letters = Letters(screen);
        return (Occurrences(letters, _head), Occurrences(letters, _tail), Placeholder().Count(screen));
    }

    private static string Letters(string text)
    {
        return string.Concat(text.Where(char.IsLetterOrDigit));
    }

    private static int Occurrences(string text, string sample)
    {
        if (sample.Length == 0) return 0;

        var count = 0;
        for (var at = text.IndexOf(sample, StringComparison.Ordinal); at >= 0;
             at = text.IndexOf(sample, at + sample.Length, StringComparison.Ordinal))
            count++;
        return count;
    }

    /// <summary>Claude Code and Antigravity: "[Pasted text #1 +39 lines]"; Codex: "[Pasted Content 1270 chars]".</summary>
    [GeneratedRegex(@"\[Pasted (text|Content) [^\]\n]*\]")]
    private static partial Regex Placeholder();
}
