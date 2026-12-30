using System.Globalization;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting.Display;

namespace AgentsToolkit.Sandbox.Logging;

/// <summary>
///     Writes a line of the played program's output to its stdout or stderr as the program prints it: the message alone,
///     values as plain text, and a line end unless the line keeps the cursor (<see cref="TerminalOutput.KeepsLine" />).
/// </summary>
internal sealed class TerminalSink(TextWriter writer) : ILogEventSink
{
    private readonly MessageTemplateTextFormatter _message = new("{Message:l}", CultureInfo.InvariantCulture);
    private readonly Lock _gate = new();

    public void Emit(LogEvent logEvent)
    {
        lock (_gate)
        {
            _message.Format(logEvent, writer);
            if (!TerminalOutput.KeepsLine(logEvent)) writer.WriteLine();
            writer.Flush();
        }
    }
}
