using AgentsTray.Core.Services.Subscriptions.Transfer.Formats;
using AgentsTray.Core.Services.Subscriptions.Transfer.Helpers;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Codex;

/// <summary>
///     The rules in a Codex <c>AGENTS.md</c> (docs/shared-memory/PLAN.md, T4): Codex has no rule files, so the rules
///     copied from another agent are one block between marker lines, a part per rule between marker lines of its own.
///     A rule for some files says so in a line, since Codex reads the whole file for every project. What a person
///     writes outside the block is never changed.
/// </summary>
public static class CodexRulesBlock
{
    /// <summary>The block's marker lines: they say that a program keeps the lines between, not which one.</summary>
    public static readonly MarkedBlock Markers = new("<!-- rules block: begin -->", "<!-- rules block: end -->");

    private const string Heading = "## Rules";
    private const string RuleBegin = "<!-- rule: ";
    private const string RuleBeginEnd = " -->";
    private const string RuleEnd = "<!-- /rule -->";
    private const string TitlePrefix = "### ";
    private const string ScopePrefix = "Applies to files matching: ";

    /// <summary>The rules of the block, in its order; none without a block.</summary>
    public static IReadOnlyList<PortableRule> Read(string? text)
    {
        if (text is null || Markers.Inner(text.Replace("\r\n", "\n")) is not { } inner) return [];

        var rules = new List<PortableRule>();
        string? name = null;
        var lines = new List<string>();
        foreach (var line in inner.Split('\n'))
            if (name is null)
            {
                if (line.StartsWith(RuleBegin, StringComparison.Ordinal) &&
                    line.EndsWith(RuleBeginEnd, StringComparison.Ordinal))
                    name = line[RuleBegin.Length..^RuleBeginEnd.Length].Trim();
            }
            else if (line.TrimEnd() == RuleEnd)
            {
                rules.Add(Rule(name, lines));
                name = null;
                lines = [];
            }
            else
            {
                lines.Add(line);
            }

        return rules;
    }

    /// <summary>The text with the rule in place of the one of its name in the block, else after the block's last.</summary>
    public static string With(string? text, PortableRule rule)
    {
        var rules = Read(text).ToList();
        var index = rules.FindIndex(existing => existing.Name == rule.Name);
        if (index < 0) rules.Add(rule);
        else rules[index] = rule;

        var parts = rules.Select(Part);
        var changed = Markers.With(text?.Replace("\r\n", "\n"), Heading + "\n\n" + string.Join("\n\n", parts));
        return text is not null && text.Contains("\r\n", StringComparison.Ordinal)
            ? changed.Replace("\n", "\r\n")
            : changed;
    }

    /// <summary>The text without the rule of that name; without the block when it was the last.</summary>
    public static string Without(string text, string name)
    {
        var rules = Read(text).Where(rule => rule.Name != name).ToList();
        var plain = text.Replace("\r\n", "\n");
        var changed = rules.Count == 0
            ? Markers.Without(plain)
            : Markers.With(plain, Heading + "\n\n" + string.Join("\n\n", rules.Select(Part)));
        return text.Contains("\r\n", StringComparison.Ordinal) ? changed.Replace("\n", "\r\n") : changed;
    }

    /// <summary>Whether the block's rule of that name says what the rule says.</summary>
    public static bool Holds(string? text, PortableRule rule)
    {
        return Read(text).FirstOrDefault(existing => existing.Name == rule.Name) is { } existing &&
               PortableNames.SameText(Part(existing), Part(rule));
    }

    private static string Part(PortableRule rule)
    {
        var lines = new List<string> { RuleBegin + rule.Name + RuleBeginEnd, TitlePrefix + rule.Name, "" };
        if (rule.Globs.Count > 0)
        {
            lines.Add(ScopePrefix + string.Join(", ", rule.Globs.Select(glob => $"`{glob}`")));
            lines.Add("");
        }

        lines.Add(PortableNames.Normalized(rule.Body).Trim('\n'));
        lines.Add(RuleEnd);
        return string.Join('\n', lines);
    }

    private static PortableRule Rule(string name, List<string> lines)
    {
        var rest = lines.SkipWhile(line => line.Length == 0).ToList();
        if (rest.Count > 0 && rest[0].StartsWith(TitlePrefix, StringComparison.Ordinal))
            rest = rest.Skip(1).SkipWhile(line => line.Length == 0).ToList();

        IReadOnlyList<string> globs = [];
        if (rest.Count > 0 && rest[0].StartsWith(ScopePrefix, StringComparison.Ordinal))
        {
            globs = rest[0][ScopePrefix.Length..]
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(glob => glob.Trim('`'))
                .ToList();
            rest = rest.Skip(1).SkipWhile(line => line.Length == 0).ToList();
        }

        return new PortableRule(name, string.Join('\n', rest).TrimEnd('\n') + "\n", globs);
    }
}
