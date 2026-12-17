using System.Text;
using AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Codex;

/// <summary>
///     A Codex custom agent: a TOML file in <c>agents/</c> of its home, one agent a file, with <c>name</c>,
///     <c>description</c> and <c>developer_instructions</c> (all three needed). Every other key and table (<c>model</c>,
///     <c>model_reasoning_effort</c>, <c>[features]</c>, <c>[skills]</c>…) is Codex's own setting of the agent. Written
///     over the folder's own file, only the three keys change and the rest of its lines stay as they were.
/// </summary>
public sealed class CodexAgentFormat : IAgentFileFormat
{
    public string Name => "codex-agent";

    public string Extension => ".toml";

    private const string NameKey = "name";
    private const string DescriptionKey = "description";
    private const string InstructionsKey = "developer_instructions";

    private static readonly string[] Carried = [NameKey, DescriptionKey, InstructionsKey];

    public IEnumerable<FileInfo> Files(DirectoryInfo root)
    {
        return root.EnumerateFiles("*" + Extension).Where(file => file.LinkTarget is null);
    }

    public PortableAgent? Parse(string text)
    {
        var document = TomlLite.Read(text);
        var top = TopLevel(document);
        if (!top.TryGetValue(NameKey, out var nameEntry) || nameEntry.Pair.Value is not string { Length: > 0 } name ||
            !top.TryGetValue(DescriptionKey, out var descriptionEntry) ||
            descriptionEntry.Pair.Value is not string { Length: > 0 } description ||
            !top.TryGetValue(InstructionsKey, out var instructionsEntry) ||
            instructionsEntry.Pair.Value is not string instructions)
            return null;

        var extras = document.Entries.Where(entry => entry.Table.Count == 0)
            .Select(entry => entry.Pair.Path[0])
            .Where(key => !Carried.Contains(key))
            .Concat(document.Tables.Select(table => table[0]))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        return new PortableAgent(name.Trim(), description.Trim(), instructions) { Extras = extras };
    }

    public string Compose(PortableAgent agent, string? over)
    {
        var wanted = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [NameKey] = agent.Name,
            [DescriptionKey] = agent.Description,
            [InstructionsKey] = agent.Instructions
        };
        if (over is null) return Fresh(wanted);

        TomlLite.Document document;
        try
        {
            document = TomlLite.Read(over);
        }
        catch (FormatException)
        {
            return Fresh(wanted);
        }

        return Over(over, TopLevel(document), wanted);
    }

    /// <summary>The top-level keys of one part each (<c>name</c>, not <c>a.b</c>), the first of a name.</summary>
    private static Dictionary<string, TomlLite.Entry> TopLevel(TomlLite.Document document)
    {
        var top = new Dictionary<string, TomlLite.Entry>(StringComparer.Ordinal);
        foreach (var entry in document.Entries.Where(entry => entry.Table.Count == 0 && entry.Pair.Path.Count == 1))
            top.TryAdd(entry.Pair.Path[0], entry);

        return top;
    }

    /// <summary>
    ///     The text with each carried key's value in place of the old one where it differs; a key it lacks goes on top.
    ///     A text that already says all of it comes back unchanged.
    /// </summary>
    private static string Over(string text, Dictionary<string, TomlLite.Entry> top, Dictionary<string, string> wanted)
    {
        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var replaced = new List<(int Start, int End, string Line)>();
        var missing = new StringBuilder();
        foreach (var key in Carried)
            if (!top.TryGetValue(key, out var entry))
                missing.Append(Line(key, wanted[key])).Append('\n');
            else if (entry.Pair.Value is not string current || current != wanted[key])
                replaced.Add((entry.Start, entry.End, Line(key, wanted[key])));

        if (replaced.Count == 0 && missing.Length == 0) return text;

        var result = new StringBuilder(text);
        foreach (var (start, end, line) in replaced.OrderByDescending(change => change.Start))
            result.Remove(start, end - start).Insert(start, line.Replace("\n", newline));

        return result.Insert(0, missing.ToString().Replace("\n", newline)).ToString();
    }

    private static string Fresh(Dictionary<string, string> wanted)
    {
        return string.Concat(Carried.Select(key => Line(key, wanted[key]) + "\n"));
    }

    private static string Line(string key, string value)
    {
        return key == InstructionsKey
            ? $"{key} = {TomlLite.MultilineText(value)}"
            : $"{key} = {TomlLite.Text(value)}";
    }
}
