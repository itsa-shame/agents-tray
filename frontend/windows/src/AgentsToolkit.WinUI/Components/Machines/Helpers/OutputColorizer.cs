using System.Text.RegularExpressions;
using AgentsToolkit.WinUI.Components.Machines.Models;

namespace AgentsToolkit.WinUI.Components.Machines.Helpers;

/// <summary>
///     Colours a run's output line by line (RunStepsView): errors, warnings and successes by what the line says, apt's
///     and dpkg's progress faint, addresses as links. An indented line under an error or a warning is part of it (apt's
///     "Err:" with its "Hash Sum mismatch" and hashes). Lines come in order; <see cref="Reset" /> starts a new text.
/// </summary>
public sealed partial class OutputColorizer
{
    private OutputKind _block = OutputKind.Plain;

    /// <summary>A new text: nothing above the next line.</summary>
    public void Reset()
    {
        _block = OutputKind.Plain;
    }

    /// <summary>The line's pieces with their colours, after the lines given before it.</summary>
    public IReadOnlyList<OutputSpan> Next(string line)
    {
        var indented = line.Length > 0 && char.IsWhiteSpace(line[0]);
        var kind = indented && _block is OutputKind.Error or OutputKind.Warning ? _block : KindOf(line);
        if (!indented) _block = kind;
        return kind == OutputKind.Quiet ? [new OutputSpan(line, kind)] : WithLinks(line, kind);
    }

    /// <summary>What one line says, on its own.</summary>
    public static OutputKind KindOf(string line)
    {
        var text = line.TrimStart();
        if (ErrorLine().IsMatch(text)) return OutputKind.Error;
        if (WarningLine().IsMatch(text)) return OutputKind.Warning;
        if (SuccessLine().IsMatch(text)) return OutputKind.Success;
        return QuietLine().IsMatch(text) ? OutputKind.Quiet : OutputKind.Plain;
    }

    private static List<OutputSpan> WithLinks(string line, OutputKind kind)
    {
        var spans = new List<OutputSpan>();
        var at = 0;
        foreach (Match link in Link().Matches(line))
        {
            if (link.Index > at) spans.Add(new OutputSpan(line[at..link.Index], kind));
            spans.Add(new OutputSpan(link.Value, OutputKind.Link));
            at = link.Index + link.Length;
        }

        if (at < line.Length || spans.Count == 0) spans.Add(new OutputSpan(line[at..], kind));
        return spans;
    }

    // apt (E:, Err:N), shells and tools (error:, fatal:, curl: (N)), check marks of failure, apt's hash mismatch.
    [GeneratedRegex(@"^(E:|Err:\d|(error|fatal|failed)\b|curl: \(\d+\)|[✗✘×])|Hash Sum mismatch", RegexOptions.IgnoreCase)]
    private static partial Regex ErrorLine();

    // apt (W:), warnings, an attempt that failed and is tried again (the setup's "apt-get failed (attempt 1)").
    [GeneratedRegex(@"^(W:|(warning|warn)\b)|\bfailed \(attempt \d+\)", RegexOptions.IgnoreCase)]
    private static partial Regex WarningLine();

    // The setup's own "installed: …" and "done.", installers' "✔ … successfully installed".
    [GeneratedRegex(@"^(installed:|done\.?$|[✔✓])|\bsuccessfully\b", RegexOptions.IgnoreCase)]
    private static partial Regex SuccessLine();

    // apt's and dpkg's progress, debconf's notes.
    [GeneratedRegex(@"^((Get|Hit|Ign):\d|Reading (package lists|state information|database)|\(Reading database|" +
                    @"Building dependency tree|Selecting previously unselected|Preparing to unpack|Unpacking |" +
                    @"Setting up |Processing triggers|Fetched |Need to get |After this operation|debconf: |" +
                    @"update-alternatives: |Created symlink |Updating certificates|Adding debian:|Running hooks)")]
    private static partial Regex QuietLine();

    [GeneratedRegex(@"https?://[^\s'""<>)\]]+")]
    private static partial Regex Link();
}
