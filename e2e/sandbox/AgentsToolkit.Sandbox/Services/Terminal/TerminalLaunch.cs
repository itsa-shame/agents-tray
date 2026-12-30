using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Clients.Hub;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Services.Terminal;

/// <summary>
///     What every terminal stand-in does with the command it is given: records it in the hub's <c>terminal</c> sink
///     (<c>folder</c>, <c>program</c>, <c>arguments</c> as the specs read them, plus the stand-in's own details) and
///     starts the program in that folder with the app's environment, no window, and its input closed at once — nobody
///     types in that terminal, so a command that waits for Enter at its end sees it pressed. On Linux and macOS the
///     program leads a process group of its own, as a real terminal starts it (<see cref="AsTerminalStarts" />), so the
///     CLI's runner can stop its session itself.
/// </summary>
public sealed class TerminalLaunch(HubClient hub, ILogger<TerminalLaunch> logger)
{
    public const int BadCommandLine = 2;
    public const string TerminalSink = "terminal";

    private const string Setsid = "/usr/bin/setsid";
    private const string Perl = "/usr/bin/perl";

    /// <summary>The process becomes its group's leader and runs the program in its place (the pid stays).</summary>
    private const string PerlGroupLeader = "setpgrp(0, 0); exec { $ARGV[0] } @ARGV or die \"exec $ARGV[0]: $!\\n\";";

    /// <summary>The sink record of one command: what the terminal was asked to run, where.</summary>
    public static JsonObject Record(string terminal, IReadOnlyList<string> args, string? folder, string? program,
        IReadOnlyList<string> arguments)
    {
        return new JsonObject
        {
            ["terminal"] = terminal,
            ["args"] = Json(args),
            ["folder"] = folder,
            ["program"] = program,
            ["arguments"] = Json(arguments)
        };
    }

    public static JsonArray Json(IEnumerable<string> items)
    {
        return new JsonArray(items.Select(item => (JsonNode?)item).ToArray());
    }

    /// <summary>
    ///     The command line that starts the program as a terminal does: on Linux in a session of its own (<c>setsid</c>,
    ///     which does not fork here: the stand-in's child leads no group), on macOS as the leader of a process group (perl's
    ///     <c>setpgrp</c>: macOS has no setsid command, and Terminal's tab is a group of its own); elsewhere as it is.
    /// </summary>
    public static (string File, IReadOnlyList<string> Arguments) AsTerminalStarts(string program,
        IReadOnlyList<string> arguments, Func<string, bool> exists)
    {
        if (OperatingSystem.IsLinux() && exists(Setsid)) return (Setsid, [program, .. arguments]);
        if (OperatingSystem.IsMacOS() && exists(Perl)) return (Perl, ["-e", PerlGroupLeader, program, .. arguments]);

        return (program, arguments);
    }

    /// <summary>Starts the program with its input closed; null (the reason on stderr) when it cannot start.</summary>
    public Process? Start(string terminal, string program, IReadOnlyList<string> arguments, string? folder)
    {
        var (file, line) = AsTerminalStarts(program, arguments, File.Exists);
        var info = new ProcessStartInfo(file)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            WorkingDirectory = folder ?? Environment.CurrentDirectory
        };
        foreach (var argument in line) info.ArgumentList.Add(argument);

        try
        {
            var process = Process.Start(info);
            process?.StandardInput.Close();
            logger.LogDebug("{Terminal} started {Program} in {Folder}: pid {Pid}", terminal, program, info.WorkingDirectory,
                process?.Id);
            return process;
        }
        catch (Exception error) when (error is Win32Exception or DirectoryNotFoundException)
        {
            logger.LogError("{Terminal} (emulated): could not start {Program}: {Reason}", terminal, program, error.Message);
            return null;
        }
    }

    /// <summary>Hands the record to the hub's <paramref name="sink" />; a hub that is gone costs only the record.</summary>
    public async Task SinkAsync(string terminal, JsonObject record, string sink = TerminalSink)
    {
        try
        {
            await hub.SinkAsync(sink, record);
        }
        catch (HttpRequestException error)
        {
            logger.LogError("{Terminal} (emulated): the hub did not take the record: {Reason}", terminal, error.Message);
        }
    }
}
