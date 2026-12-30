using System.Text.Json;
using AgentsToolkit.TestEngine.Storage;
using AgentsToolkit.TestEngine.Storage.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.TestEngine.Tests.Storage;

public sealed class ActionJournalTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("at-journal-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void Entries_are_numbered_written_as_lines_and_handed_to_subscribers()
    {
        var seen = new List<JournalEntry>();
        using (var journal = new ActionJournal(_folder.FullName, NullLogger.Instance))
        {
            using (journal.Subscribe(seen.Add))
            {
                journal.Append(new JournalEntry(JournalOrigin.Engine, "action", "click", "settings", "settings-ok",
                    "CardButton", new Dictionary<string, object?> { ["button"] = "primary" }));
                journal.Append(new JournalEntry(JournalOrigin.App, "window", "closed", "settings"));
            }

            journal.Append(new JournalEntry(JournalOrigin.User, "note", "after unsubscribing"));
        }

        Assert.Equal([1L, 2L], seen.Select(entry => entry.Seq));
        var lines = File.ReadAllLines(Path.Combine(_folder.FullName, "ui-actions.jsonl"));
        Assert.Equal(3, lines.Length);
        using var first = JsonDocument.Parse(lines[0]);
        Assert.Equal("engine", first.RootElement.GetProperty("origin").GetString());
        Assert.Equal("settings-ok", first.RootElement.GetProperty("target").GetString());
        Assert.Equal("primary", first.RootElement.GetProperty("args").GetProperty("button").GetString());
        Assert.False(first.RootElement.TryGetProperty("before", out _));
        Assert.Equal(3, JsonDocument.Parse(lines[2]).RootElement.GetProperty("seq").GetInt64());
    }

    [Fact]
    public void A_failing_subscriber_does_not_stop_the_journal()
    {
        using var journal = new ActionJournal(_folder.FullName, NullLogger.Instance);
        using var _ = journal.Subscribe(_ => throw new IOException("gone"));

        var written = journal.Append(new JournalEntry(JournalOrigin.App, "shell", "card-shown"));

        Assert.Equal(1, written.Seq);
    }
}
