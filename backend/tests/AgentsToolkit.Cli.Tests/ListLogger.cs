using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Tests;

/// <summary>A logger for the tests: keeps every line it is given, formatted, with its level and exception.</summary>
internal sealed class ListLogger : ILogger
{
    public IReadOnlyList<LogLine> Lines => [.. _lines];

    private readonly ConcurrentQueue<LogLine> _lines = new();

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
    {
        return null;
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        return true;
    }

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        _lines.Enqueue(new LogLine(logLevel, formatter(state, exception), exception));
    }

    /// <summary>The texts of the lines at <paramref name="level" />.</summary>
    public IReadOnlyList<string> At(LogLevel level)
    {
        return [.. Lines.Where(line => line.Level == level).Select(line => line.Text)];
    }

    public sealed record LogLine(LogLevel Level, string Text, Exception? Error);
}
