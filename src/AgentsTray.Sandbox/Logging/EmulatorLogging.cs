using AgentsTray.Core.Logging;
using AgentsTray.Core.Platform;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;
using Serilog.Extensions.Logging;

namespace AgentsTray.Sandbox.Logging;

/// <summary>
///     The emulator's loggers. What the played program prints goes to the terminal as the program prints it — Information
///     on stdout, Warning and above on stderr, the text alone — because the app reads it back (<c>claude --version</c>,
///     <c>security … -w</c>). In a sandbox every line also goes to <c>&lt;sandbox&gt;/logs/emulator-&lt;role&gt;-yyyyMMdd.log</c>
///     (<see cref="AppLogging" />'s format), with the emulator's own trace at Debug (the hub, the steps, their failures
///     with the stack), which never reaches the terminal, and without the secrets the program prints
///     (<see cref="TerminalOutput" />). The harness keeps that file with a failed test.
/// </summary>
public static class EmulatorLogging
{
    public const string LogFolderName = "logs";

    public static ILoggerFactory Create(string role, string? logDir, TextWriter output, TextWriter errors)
    {
        var configuration = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Logger(terminal => terminal
                .Filter.ByIncludingOnly(line => line.Level == LogEventLevel.Information)
                .WriteTo.Sink(new TerminalSink(output)))
            .WriteTo.Logger(terminal => terminal
                .Filter.ByIncludingOnly(line => line.Level >= LogEventLevel.Warning)
                .WriteTo.Sink(new TerminalSink(errors)));
        if (logDir is not null)
            configuration.WriteTo.Logger(file =>
                AppLogging.WriteFile(file.Filter.ByExcluding(TerminalOutput.IsSecret), logDir, $"emulator-{role}"));

        return new SerilogLoggerFactory(configuration.CreateLogger(), true);
    }

    /// <summary>The sandbox's log folder, next to the sandbox file; null outside a sandbox (the terminal only).</summary>
    public static string? LogFolder()
    {
        var sandboxFile = Environment.GetEnvironmentVariable(Machine.SandboxVariable);
        return !string.IsNullOrEmpty(sandboxFile) && Path.IsPathFullyQualified(sandboxFile)
            ? Path.Combine(Path.GetDirectoryName(sandboxFile)!, LogFolderName)
            : null;
    }
}
