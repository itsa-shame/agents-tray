using AgentsToolkit.Core.Services.Memory.Browse;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Tests.Services.Memory.Browse;

/// <summary>The record of which agent wrote which version, kept by several processes in one file.</summary>
public sealed class MemoryWriteJournalTests
{
    [Fact]
    public void What_was_appended_is_read_and_a_damaged_line_costs_only_itself()
    {
        using var temp = new TempDir();
        var journal = new MemoryWriteJournal(temp.Combine("memory"));
        Assert.Empty(journal.Read());

        journal.Append([new MemoryWrite("v1", AgentKind.Claude, "main", "s1"), new MemoryWrite("v2", AgentKind.Codex, null, null)]);
        journal.Append([new MemoryWrite("v4", null, null, null)]);
        File.AppendAllText(temp.Combine("memory", MemoryWriteJournal.FileName), "{\"version\":\"cut\n{\"version\":\"v0\"}\n");
        journal.Append([new MemoryWrite("v3", AgentKind.Antigravity, "work", null)]);

        var read = journal.Read();
        Assert.Equal(["v1", "v2", "v3", "v4"], read.Keys.Order());
        Assert.Null(read["v4"].Agent);
        Assert.Equal(new MemoryWrite("v1", AgentKind.Claude, "main", "s1"), read["v1"]);
        Assert.Equal(new MemoryWrite("v2", AgentKind.Codex, null, null), read["v2"]);

        journal.Forget();
        Assert.Empty(journal.Read());
    }

    [Fact]
    public void Writers_at_the_same_time_lose_no_line()
    {
        using var temp = new TempDir();
        var folder = temp.Combine("memory");

        Parallel.For(0, 40, new ParallelOptions { MaxDegreeOfParallelism = 4 }, number =>
            new MemoryWriteJournal(folder).Append([new MemoryWrite($"v{number}", AgentKind.Claude, "main", null)]));

        Assert.Equal(40, new MemoryWriteJournal(folder).Read().Count);
    }
}
