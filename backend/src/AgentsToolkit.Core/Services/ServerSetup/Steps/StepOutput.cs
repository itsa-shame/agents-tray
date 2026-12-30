using System.Text.RegularExpressions;

namespace AgentsToolkit.Core.Services.ServerSetup.Steps;

/// <summary>
///     What a step printed, split into the lines the tray reads (<c>agents-toolkit-&lt;kind&gt;: &lt;text&gt;</c>, written by
///     <c>at_mark</c> in lib.sh and by the wrapper; a root helper installed by an older version writes <c>agents-tray-</c>) and the rest, which is the step's own output for the progress list.
/// </summary>
public sealed partial record StepOutput(IReadOnlyList<StepMark> Marks, IReadOnlyList<string> Text)
{
    /// <summary>Whether the script itself ran (it marks its start first): sudo let it, the wrapper got it whole.</summary>
    public bool Started => Has(Step, "start");

    /// <summary>The kinds the scripts print.</summary>
    public const string Step = "step";
    public const string Fact = "fact";
    public const string Record = "record";
    public const string Elevation = "elevation";
    public const string Refused = "refused";
    public const string Result = "result";
    public const string Kept = "kept";
    public const string Job = "job";
    public const string Version = "version";
    public const string Build = "build";

    public static StepOutput Of(IEnumerable<string> lines)
    {
        var marks = new List<StepMark>();
        var text = new List<string>();
        foreach (var line in lines)
            if (MarkOf(line) is { } mark) marks.Add(mark);
            else text.Add(line);

        return new StepOutput(marks, text);
    }

    /// <summary>The line as a mark; null for a line of the step's own output.</summary>
    public static StepMark? MarkOf(string line)
    {
        var match = MarkPattern().Match(line);
        return match.Success ? new StepMark(match.Groups[1].Value, match.Groups[2].Value.TrimEnd('\r')) : null;
    }

    /// <summary>The first value of a kind; null when the step printed none.</summary>
    public string? First(string kind)
    {
        return Marks.FirstOrDefault(mark => mark.Kind == kind)?.Value;
    }

    public IEnumerable<string> All(string kind)
    {
        return Marks.Where(mark => mark.Kind == kind).Select(mark => mark.Value);
    }

    public bool Has(string kind, string value)
    {
        return Marks.Any(mark => mark.Kind == kind && mark.Value == value);
    }

    /// <summary>The facts (<c>agents-toolkit-fact: name=value</c>) by name, the first of each.</summary>
    public IReadOnlyDictionary<string, string> Facts()
    {
        var facts = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var fact in All(Fact))
        {
            var equals = fact.IndexOf('=', StringComparison.Ordinal);
            if (equals > 0) facts.TryAdd(fact[..equals], fact[(equals + 1)..]);
        }

        return facts;
    }

    [GeneratedRegex(@"\Aagents-(?:toolkit|tray)-([a-z]+): ?(.*)\z")]
    private static partial Regex MarkPattern();
}
