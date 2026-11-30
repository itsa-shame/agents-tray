using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli;

/// <summary>
///     A logger that creates the real one at its first line: the status-line command runs on every refresh and normally
///     logs nothing, so it never starts Serilog or opens the file.
/// </summary>
internal sealed class LazyLogger(Func<ILogger> create) : ILogger
{
    private readonly Lazy<ILogger> _logger = new(create);

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
    {
        return _logger.Value.BeginScope(state);
    }

    /// <summary>Answered without the real logger, so asking does not create it; the file takes Information and above.</summary>
    public bool IsEnabled(LogLevel logLevel)
    {
        return logLevel >= LogLevel.Information && logLevel != LogLevel.None;
    }

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        _logger.Value.Log(logLevel, eventId, state, exception, formatter);
    }
}