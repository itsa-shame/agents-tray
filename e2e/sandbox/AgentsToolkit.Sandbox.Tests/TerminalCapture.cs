using AgentsToolkit.Sandbox.Logging;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Tests;

/// <summary>
///     The emulator's real loggers (<see cref="EmulatorLogging" />) with the terminal captured: what a played program
///     prints on stdout (<see cref="Output" />) and stderr (<see cref="Errors" />), byte for byte, lines ended with
///     <c>\n</c>; and the log file when a folder is given.
/// </summary>
internal sealed class TerminalCapture : IDisposable
{
    public string Output => _output.ToString();

    public string Errors => _errors.ToString();

    public ILoggerFactory Logs { get; }

    private readonly StringWriter _errors = new() { NewLine = "\n" };
    private readonly StringWriter _output = new() { NewLine = "\n" };

    public TerminalCapture(string? logDir = null)
    {
        Logs = EmulatorLogging.Create("test", logDir, _output, _errors);
    }

    public void Dispose()
    {
        Logs.Dispose();
        _output.Dispose();
        _errors.Dispose();
    }

    public ILogger<T> Logger<T>()
    {
        return Logs.CreateLogger<T>();
    }
}
