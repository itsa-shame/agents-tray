using System.Diagnostics;
using System.Globalization;
using System.Text;
using Xunit.Abstractions;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     A long run's log: each line stamped with the time since the start, written to the test's output and, when
///     <see cref="FileVariable" /> names a file, appended there as it happens (the test's output shows only at its end).
///     Stages log their duration.
/// </summary>
internal sealed class RunLog(ITestOutputHelper output, string? file) : IDisposable
{
    /// <summary>A file the log is mirrored to while the test runs.</summary>
    public const string FileVariable = "AGENTS_TOOLKIT_TEST_SERVER_LOG";

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly object _gate = new();
    private readonly StreamWriter? _file = file is null ? null : new StreamWriter(file, true, new UTF8Encoding(false));

    public void Dispose()
    {
        lock (_gate)
        {
            _file?.Dispose();
        }
    }

    public static RunLog Open(ITestOutputHelper output)
    {
        return new RunLog(output, Environment.GetEnvironmentVariable(FileVariable) is { Length: > 0 } file ? file : null);
    }

    public void Line(string text)
    {
        var line = $"[{_clock.Elapsed.TotalSeconds.ToString("0000.0", CultureInfo.InvariantCulture)}] {text}";
        lock (_gate)
        {
            try
            {
                output.WriteLine(line);
            }
            catch (InvalidOperationException)
            {
                // After the test's end: the file still gets it.
            }

            _file?.WriteLine(line);
            _file?.Flush();
        }
    }

    /// <summary>A stage of the run, its start and its duration logged.</summary>
    public async Task<T> StageAsync<T>(string name, Func<Task<T>> body)
    {
        Line($"=== {name}");
        var started = _clock.Elapsed;
        try
        {
            return await body();
        }
        finally
        {
            Line($"=== {name}: {(_clock.Elapsed - started).TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture)} s");
        }
    }

    public Task StageAsync(string name, Func<Task> body)
    {
        return StageAsync(name, async () =>
        {
            await body();
            return true;
        });
    }

    /// <summary>This log as a test output, for the loggers of the code under test.</summary>
    public ITestOutputHelper AsOutput()
    {
        return new Output(this);
    }

    private sealed class Output(RunLog log) : ITestOutputHelper
    {
        public void WriteLine(string message)
        {
            log.Line(message);
        }

        public void WriteLine(string format, params object[] args)
        {
            log.Line(string.Format(CultureInfo.InvariantCulture, format, args));
        }
    }
}
