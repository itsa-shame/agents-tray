using Microsoft.Extensions.Logging;
using Serilog.Events;

namespace AgentsToolkit.Sandbox.Logging;

/// <summary>
///     The lines of a played program's output that need more than <c>LogInformation</c>: a prompt that keeps the cursor
///     on its line for the answer, marked with a logging scope that <see cref="EmulatorLogging" />'s terminal sink reads.
/// </summary>
public static class TerminalOutput
{
    private const string KeepsLineProperty = "TerminalKeepsLine";

    extension(ILogger logger)
    {
        /// <summary>A prompt the answer is typed after, on the same line (<c>Paste code here if prompted &gt; </c>).</summary>
        public void LogPrompt(string prompt)
        {
            using (logger.BeginScope(new Dictionary<string, object> { [KeepsLineProperty] = true }))
            {
                logger.LogInformation("{Prompt}", prompt);
            }
        }
    }

    internal static bool KeepsLine(LogEvent logEvent)
    {
        return logEvent.Properties.ContainsKey(KeepsLineProperty);
    }
}
