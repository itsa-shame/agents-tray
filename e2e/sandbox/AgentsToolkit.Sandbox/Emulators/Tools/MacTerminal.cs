using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Services.Terminal;
using AgentsToolkit.Sandbox.Services.Terminal.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Emulators.Tools;

/// <summary>
///     Plays <c>/usr/bin/osascript</c>, which the sandbox maps to its <c>bin</c> on macOS, for the scripts the app runs:
///     <list type="bullet">
///         <item>
///             Terminal's <c>do script</c> with the shell command as the first argument: recorded (the command's folder,
///             program and arguments) and run through <c>/bin/sh -c</c> in no window (<see cref="TerminalLaunch" />); the
///             variant that closes its window when done waits for the command, as the real script does. Prints the tab
///             as AppleScript names it.
///         </item>
///         <item>The automation permission probe: <c>granted</c> (no Apple event is sent in a sandbox).</item>
///         <item>Anything else (focusing a session's tab): recorded in the hub's <c>osascript</c> sink, nothing printed.</item>
///     </list>
/// </summary>
public sealed class MacTerminal(EmulatorContext context) : IEmulator
{
    public const string Name = "osascript";
    public const string Shell = "/bin/sh";

    private readonly ILogger _logger = context.Logs.CreateLogger<MacTerminal>();
    private readonly TerminalLaunch _launch = new(context.Hub, context.Logs.CreateLogger<TerminalLaunch>());

    public async Task<int> RunAsync()
    {
        var request = OsaScriptCommandLine.Parse(context.Args);
        if (request.ProbesPermission)
        {
            _logger.LogInformation("granted");
            return 0;
        }

        if (!request.RunsInTerminal || request.Argv.Count == 0)
        {
            await _launch.SinkAsync(Name, new JsonObject
            {
                ["script"] = TerminalLaunch.Json(request.Script),
                ["argv"] = TerminalLaunch.Json(request.Argv)
            }, Name);
            return 0;
        }

        return await RunInTerminalAsync(request, request.Argv[0]);
    }

    private async Task<int> RunInTerminalAsync(OsaScriptCommandLine request, string command)
    {
        var (folder, program, arguments) = OsaScriptCommandLine.ShellCommand(command);
        var record = TerminalLaunch.Record("Terminal.app", context.Args, folder, program, arguments);
        record["command"] = command;
        var started = _launch.Start(Name, Shell, ["-c", command], folder);
        record["pid"] = started?.Id;
        await _launch.SinkAsync(Name, record);
        if (started is null) return TerminalLaunch.BadCommandLine;

        _logger.LogInformation("tab 1 of window id {Id}", started.Id);
        if (request.ClosesWhenDone) await started.WaitForExitAsync();
        return 0;
    }
}
