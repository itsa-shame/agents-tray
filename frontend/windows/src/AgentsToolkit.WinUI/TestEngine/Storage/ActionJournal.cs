using System.Text.Json;
using AgentsToolkit.WinUI.TestEngine.Helpers;
using AgentsToolkit.WinUI.TestEngine.Storage.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.WinUI.TestEngine.Storage;

/// <summary>
///     The journal of a test run: every entry numbered, appended to <c>ui-actions.jsonl</c> in the artifacts folder (one
///     JSON object per line) and handed to the subscribers (the control connections). Safe from any thread.
/// </summary>
public sealed class ActionJournal : IDisposable
{
    public string FilePath { get; }

    private readonly Lock _gate = new();
    private readonly ILogger _logger;
    private readonly List<Action<JournalEntry>> _subscribers = [];
    private readonly StreamWriter _writer;
    private bool _disposed;
    private long _seq;

    public ActionJournal(string artifactsDir, ILogger logger)
    {
        _logger = logger;
        FilePath = Path.Combine(artifactsDir, "ui-actions.jsonl");
        Directory.CreateDirectory(artifactsDir);
        _writer = new StreamWriter(new FileStream(FilePath, FileMode.Append, FileAccess.Write, FileShare.Read))
            { AutoFlush = true };
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _subscribers.Clear();
            _writer.Dispose();
        }
    }

    /// <summary>Numbers the entry, writes it and tells the subscribers; returns it as written.</summary>
    public JournalEntry Append(JournalEntry entry)
    {
        JournalEntry written;
        Action<JournalEntry>[] subscribers;
        lock (_gate)
        {
            written = entry with { Seq = ++_seq, Time = DateTimeOffset.UtcNow };
            if (_disposed) return written;

            _writer.WriteLine(JsonSerializer.Serialize(written, RpcJson.Options));
            subscribers = [.. _subscribers];
        }

        foreach (var subscriber in subscribers) Notify(subscriber, written);

        return written;
    }

    /// <summary>Hands every entry from now on to <paramref name="subscriber" /> until the result is disposed.</summary>
    public IDisposable Subscribe(Action<JournalEntry> subscriber)
    {
        lock (_gate)
        {
            _subscribers.Add(subscriber);
        }

        return new Subscription(() =>
        {
            lock (_gate)
            {
                _subscribers.Remove(subscriber);
            }
        });
    }

    private void Notify(Action<JournalEntry> subscriber, JournalEntry entry)
    {
        try
        {
            subscriber(entry);
        }
        catch (Exception error) when (error is IOException or ObjectDisposedException or InvalidOperationException)
        {
            // A client that went away; its connection unsubscribes as it closes.
            _logger.LogDebug(error, "test engine: a journal subscriber failed");
        }
    }

    private sealed class Subscription(Action dispose) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0) dispose();
        }
    }
}
