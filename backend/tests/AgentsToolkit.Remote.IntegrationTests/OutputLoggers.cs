using Microsoft.Extensions.Logging;
using Xunit.Abstractions;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>The code under test logs into the test's output, so a failed step shows what ssh and the backends said.</summary>
internal sealed class OutputLoggers(ITestOutputHelper output) : ILoggerProvider
{
    public static ILoggerFactory For(ITestOutputHelper output)
    {
        return LoggerFactory.Create(builder => builder.AddProvider(new OutputLoggers(output)));
    }

    public ILogger CreateLogger(string categoryName)
    {
        return new Logger(output, categoryName);
    }

    public void Dispose()
    {
    }

    private sealed class Logger(ITestOutputHelper output, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return logLevel >= LogLevel.Information;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            try
            {
                output.WriteLine($"{logLevel,-11} {category}: {formatter(state, exception)}{(exception is null ? "" : $" ({exception.GetType().Name}: {exception.Message})")}");
            }
            catch (InvalidOperationException)
            {
                // A line logged after the test ended (ssh's last stderr line): nowhere to show it.
            }
        }
    }
}
