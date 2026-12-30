using System.Globalization;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Memory.Helpers;

/// <summary>How the memory browser words a page: who wrote it, when, what it is and where (docs/memory-browser/PLAN.md).</summary>
public static class MemoryWords
{
    /// <summary>"Claude · Work", "Codex · server build", "import of Claude's notes", "not recorded".</summary>
    /// <param name="account">The subscription's name by its id; null for one that is not there any more.</param>
    /// <param name="machine">The server's name by its id.</param>
    public static string Writer(Texts t, MemoryWriter writer, Func<string, string?> account, Func<string, string> machine)
    {
        switch (writer.Kind)
        {
            case MemoryWriterKind.Import:
                return writer.Agent is { } source
                    ? Texts.Fill(t.MemoryWriterImport, AgentKinds.DisplayName(source))
                    : t.MemoryWriterUnknown;
            case MemoryWriterKind.User:
                return t.MemoryWriterUser;
            case MemoryWriterKind.Store:
                return t.MemoryWriterStore;
            case MemoryWriterKind.Agent:
                var name = writer.Agent is { } agent ? AgentKinds.DisplayName(agent) : t.MemoryWriterAgent;
                var place = writer.MachineId is { } server
                    ? Texts.Fill(t.MemoryWriterServer, machine(server))
                    : writer.AccountId is { } id ? account(id) ?? id : null;
                return place is null ? name : $"{name} · {place}";
            default:
                return t.MemoryWriterUnknown;
        }
    }

    /// <summary>"25.12.2026 20:53", this computer's time.</summary>
    public static string When(DateTimeOffset time)
    {
        return time.ToLocalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
    }

    /// <summary>"25.12.2026 20:53 · Claude · Work".</summary>
    public static string WhenAndWho(DateTimeOffset time, string writer)
    {
        return $"{When(time)} · {writer}";
    }

    public static string Project(Texts t, string project)
    {
        return project == MemoryImportGroup.AllProjects ? t.MemoryImportAllProjects : project;
    }

    /// <summary>The store's kind in words; one the tray does not know as the store spells it.</summary>
    public static string Kind(Texts t, string kind)
    {
        return kind switch
        {
            "fact" => t.MemoryKindFact,
            "rule" => t.MemoryKindRule,
            "decision" => t.MemoryKindDecision,
            "gotcha" => t.MemoryKindGotcha,
            "session" => t.MemoryKindSession,
            "lint-report" => t.MemoryKindReport,
            "" => t.MemoryKindNote,
            _ => kind
        };
    }
}
