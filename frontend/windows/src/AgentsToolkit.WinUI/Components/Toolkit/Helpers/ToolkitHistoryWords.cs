using System.Globalization;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.WinUI.Components.Toolkit.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Toolkit.Helpers;

/// <summary>How the Toolkit page and the history's sheet word the history (docs/toolkit-history/PLAN.md).</summary>
public static class ToolkitHistoryWords
{
    /// <summary>The entries a line names before it ends with "…".</summary>
    public const int ShownEntries = 3;

    public static string Cause(Texts t, ToolkitHistoryCause cause)
    {
        return cause switch
        {
            ToolkitHistoryCause.Started => t.ToolkitCauseStarted,
            ToolkitHistoryCause.Pass => t.ToolkitCausePass,
            ToolkitHistoryCause.Merge => t.ToolkitCauseMerge,
            ToolkitHistoryCause.Join => t.ToolkitCauseJoin,
            ToolkitHistoryCause.Resolve => t.ToolkitCauseResolve,
            ToolkitHistoryCause.Restore => t.ToolkitCauseRestore,
            ToolkitHistoryCause.Undo => t.ToolkitCauseUndo,
            _ => t.ToolkitCauseOff
        };
    }

    public static string Change(Texts t, ToolkitHistoryChange change)
    {
        return change switch
        {
            ToolkitHistoryChange.Added => t.ToolkitHistoryAdded,
            ToolkitHistoryChange.Changed => t.ToolkitHistoryChanged,
            _ => t.ToolkitHistoryRemoved
        };
    }

    /// <summary>"Changed in a subscription · from Main (Claude)".</summary>
    public static string Title(Texts t, ToolkitHistoryRecordInfo record, Func<string, string> folderName)
    {
        var origins = record.Entries.SelectMany(entry => entry.Origins).Distinct(StringComparer.Ordinal)
            .Select(id => Folder(record, id, folderName)).ToList();
        var cause = Cause(t, record.Cause);
        return origins.Count == 0 ? cause : $"{cause} · {Texts.Fill(t.ToolkitHistoryFrom, string.Join(", ", origins))}";
    }

    /// <summary>"skill review — changed · rule style — added · …".</summary>
    public static string Entries(Texts t, IReadOnlyList<ToolkitHistoryEntryInfo> entries)
    {
        var shown = entries.Take(ShownEntries).Select(entry => Entry(t, entry.Kind, entry.Name, entry.Change));
        return string.Join(" · ", entries.Count > ShownEntries ? shown.Append("…") : shown);
    }

    /// <summary>"skill review — changed".</summary>
    public static string Entry(Texts t, ToolkitKind kind, string name, ToolkitHistoryChange change)
    {
        return $"{ToolkitWords.Entry(t, kind, name)} — {Change(t, change)}";
    }

    /// <summary>An entry from its written key (<c>skills/review</c>): "skill review".</summary>
    public static string Key(Texts t, string key)
    {
        var slash = key.IndexOf('/');
        if (slash < 0) return key;

        var kind = key[..slash] switch
        {
            "skills" => ToolkitKind.Skills,
            "rules" => ToolkitKind.Rules,
            "agents" => ToolkitKind.Agents,
            _ => ToolkitKind.Servers
        };
        return ToolkitWords.Entry(t, kind, key[(slash + 1)..]);
    }

    /// <summary>A folder by today's names; one no longer known by the names the record kept.</summary>
    public static string Folder(ToolkitHistoryRecordInfo record, string id, Func<string, string> folderName)
    {
        var name = folderName(id);
        if (name != id || record.Folders.FirstOrDefault(folder => folder.Id == id) is not { } kept) return name;

        return kept.Machine is null ? kept.Subscription : $"{kept.Subscription} · {kept.Machine}";
    }

    /// <summary>When a change was recorded, local time: "18.12 10:15".</summary>
    public static string When(DateTimeOffset at)
    {
        return at.ToLocalTime().ToString("dd.MM HH:mm", CultureInfo.InvariantCulture);
    }

    /// <summary>A part of an entry: a skill's file by its path, else its kind ("Claude Code's own file").</summary>
    public static string Part(Texts t, ToolkitTextDiff text)
    {
        return text.Kind switch
        {
            ToolkitTextKind.File => text.Name,
            ToolkitTextKind.Body => t.ToolkitTextBody,
            ToolkitTextKind.Instructions => t.ToolkitTextInstructions,
            ToolkitTextKind.Settings => t.ToolkitTextSettings,
            ToolkitTextKind.Native => Texts.Fill(t.ToolkitTextNative, Agent(text.Name)),
            _ => Texts.Fill(t.ToolkitTextHidden, Agent(text.Name))
        };
    }

    /// <summary>The agent of a native format (<c>claude-rule</c>, <c>codex-agent</c>, <c>agy-server</c>).</summary>
    public static string Agent(string format)
    {
        var prefix = format.Split('-', 2)[0];
        return prefix switch
        {
            "claude" => AgentKinds.DisplayName(AgentKind.Claude),
            "codex" => AgentKinds.DisplayName(AgentKind.Codex),
            "agy" => AgentKinds.DisplayName(AgentKind.Antigravity),
            _ => format
        };
    }

    /// <summary>An entry's diff as lines: each part's heading, its hunks with a gap between them, or a note.</summary>
    public static IReadOnlyList<ToolkitDiffRow> Lines(Texts t, IReadOnlyList<ToolkitTextDiff> texts)
    {
        var rows = new List<ToolkitDiffRow>();
        foreach (var text in texts)
        {
            rows.Add(new ToolkitDiffRow($"{Part(t, text)} — {Change(t, text.Change)}", isHeader: true));
            if (text.Binary)
                rows.Add(new ToolkitDiffRow(Texts.Fill(t.ToolkitDiffBinary, Size(text.OldSize), Size(text.NewSize))));
            else if (text.OnlyLineEndings) rows.Add(new ToolkitDiffRow(t.ToolkitDiffLineEndings));

            for (var index = 0; index < text.Hunks.Count; index++)
            {
                if (index > 0) rows.Add(new ToolkitDiffRow("⋯"));
                rows.AddRange(text.Hunks[index].Lines.Select(Line));
            }
        }

        return rows.Select((row, index) =>
            new ToolkitDiffRow(row.Text, row.IsHeader, row.IsAdded, row.IsRemoved) { Index = index }).ToList();
    }

    private static ToolkitDiffRow Line(ToolkitDiffLine line)
    {
        return line.Kind switch
        {
            ToolkitDiffLineKind.Added => new ToolkitDiffRow("+ " + line.Text, isAdded: true),
            ToolkitDiffLineKind.Removed => new ToolkitDiffRow("− " + line.Text, isRemoved: true),
            _ => new ToolkitDiffRow("  " + line.Text)
        };
    }

    private static string Size(long? bytes)
    {
        return bytes?.ToString(CultureInfo.InvariantCulture) ?? "—";
    }
}
