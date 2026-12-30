using System.Globalization;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace AgentsToolkit.Core.Logging;

/// <summary>
///     The log of one kind of process ("app", "cli"): Serilog rolling files under the app's log folder, read through
///     Microsoft.Extensions.Logging. A new file each day and past <see cref="FileSizeLimit" />
///     (<c>app-20261130.log</c>, <c>app-20261130_001.log</c>), the last <see cref="RetainedFiles" /> kept. Shared, because
///     several processes write at once: the status-line CLI runs on every refresh, and a second app start (--show, --exit)
///     logs before it hands over. Never logs tokens.
/// </summary>
public static class AppLogging
{
    public const long FileSizeLimit = 1_000_000;
    public const int RetainedFiles = 7;

    /// <summary>
    ///     One line per event; an exception follows with its stack. Values as plain text (<c>:l</c>): strings without
    ///     quotes, and without <c>:j</c> an enum or a bool is not written as JSON (<c>"Windows"</c>, <c>true</c>).
    /// </summary>
    private const string OutputTemplate =
        "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} {Level:u3} {SourceContext}: {Message:l}{NewLine}{Exception}";

    /// <summary>
    ///     The logger behind the process's ILoggerFactory (SerilogLoggerFactory / AddSerilog). Dispose it when the
    ///     process exits: that closes the shared file.
    /// </summary>
    public static Logger Create(string logDir, string name, long fileSizeLimit = FileSizeLimit)
    {
        return Configure(logDir, name, fileSizeLimit).CreateLogger();
    }

    /// <summary>The configuration behind <see cref="Create" />, for a process that adds its own sinks (the CLI's terminal).</summary>
    public static LoggerConfiguration Configure(string logDir, string name, long fileSizeLimit = FileSizeLimit)
    {
        var configuration = new LoggerConfiguration()
            .MinimumLevel.Information()
            // MAUI reports binding and layout details at Information; only its warnings and errors belong here.
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning);
        return WriteFile(configuration, logDir, name, fileSizeLimit);
    }

    /// <summary>
    ///     Adds the rolling file of <see cref="Configure" /> to <paramref name="configuration" />: for a process that sets
    ///     its own levels and filters (the sandbox emulator's file takes Debug and leaves secrets out).
    /// </summary>
    public static LoggerConfiguration WriteFile(LoggerConfiguration configuration, string logDir, string name,
        long fileSizeLimit = FileSizeLimit)
    {
        return configuration
            .WriteTo.File(
                Path.Combine(logDir, name + "-.log"),
                formatProvider: CultureInfo.InvariantCulture,
                outputTemplate: OutputTemplate,
                fileSizeLimitBytes: fileSizeLimit,
                rollingInterval: RollingInterval.Day,
                rollOnFileSizeLimit: true,
                retainedFileCountLimit: RetainedFiles,
                shared: true);
    }
}