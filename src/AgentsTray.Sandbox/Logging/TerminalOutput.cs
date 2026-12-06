using Microsoft.Extensions.Logging;
using Serilog.Events;

namespace AgentsTray.Sandbox.Logging;

/// <summary>
///     The lines of a played program's output that need more than <c>LogInformation</c>: a secret it prints (a token, a
///     stored password), which goes to the terminal only and never into the log file, and a prompt that keeps the cursor
///     on its line for the answer. Both are marked with a logging scope that <see cref="EmulatorLogging" />'s sinks read.
/// </summary>
public static class TerminalOutput
{
    private const string SecretProperty = "TerminalSecret";
    private const string KeepsLineProperty = "TerminalKeepsLine";

    extension(ILogger logger)
    {
        /// <summary>A secret the program prints: on the terminal only.</summary>
        /// <param name="secret">The secret, printed as it is.</param>
        /// <param name="lineEnd">False for a tool that prints it alone, without a line end (<c>secret-tool lookup</c>).</param>
        public void LogSecret(string secret, bool lineEnd = true)
        {
            var marks = new Dictionary<string, object> { [SecretProperty] = true };
            if (!lineEnd) marks[KeepsLineProperty] = true;

            using (logger.BeginScope(marks))
            {
                logger.LogInformation("{Secret}", secret);
            }
        }

        /// <summary>A prompt the answer is typed after, on the same line (<c>Paste code here if prompted &gt; </c>).</summary>
        public void LogPrompt(string prompt)
        {
            using (logger.BeginScope(new Dictionary<string, object> { [KeepsLineProperty] = true }))
            {
                logger.LogInformation("{Prompt}", prompt);
            }
        }
    }

    internal static bool IsSecret(LogEvent logEvent)
    {
        return logEvent.Properties.ContainsKey(SecretProperty);
    }

    internal static bool KeepsLine(LogEvent logEvent)
    {
        return logEvent.Properties.ContainsKey(KeepsLineProperty);
    }
}
