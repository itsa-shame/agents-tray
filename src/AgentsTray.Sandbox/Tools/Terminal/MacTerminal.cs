using System.Text.Json.Nodes;
using AgentsTray.Sandbox.Hub;

namespace AgentsTray.Sandbox.Tools.Terminal;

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
public sealed class MacTerminal(IReadOnlyList<string> args, HubClient hub)
{
    public const string Name = "osascript";
    public const string Shell = "/bin/sh";

    public async Task<int> RunAsync()
    {
        using (hub)
        {
            var request = OsaScriptCommandLine.Parse(args);
            if (request.ProbesPermission)
            {
                Console.WriteLine("granted");
                return 0;
            }

            if (!request.RunsInTerminal || request.Argv.Count == 0)
            {
                await TrySinkOtherAsync(request);
                return 0;
            }

            return await RunInTerminalAsync(request, request.Argv[0]);
        }
    }

    private async Task<int> RunInTerminalAsync(OsaScriptCommandLine request, string command)
    {
        var (folder, program, arguments) = OsaScriptCommandLine.ShellCommand(command);
        var record = TerminalLaunch.Record("Terminal.app", args, folder, program, arguments);
        record["command"] = command;
        var started = TerminalLaunch.Start(Name, Shell, ["-c", command], folder);
        record["pid"] = started?.Id;
        await TerminalLaunch.SinkAsync(hub, Name, record);
        if (started is null) return TerminalLaunch.BadCommandLine;

        Console.WriteLine($"tab 1 of window id {started.Id}");
        if (request.ClosesWhenDone) await started.WaitForExitAsync();
        return 0;
    }

    private async Task TrySinkOtherAsync(OsaScriptCommandLine request)
    {
        try
        {
            await hub.SinkAsync(Name, new JsonObject
            {
                ["script"] = new JsonArray(request.Script.Select(line => (JsonNode?)line).ToArray()),
                ["argv"] = new JsonArray(request.Argv.Select(arg => (JsonNode?)arg).ToArray())
            });
        }
        catch (HttpRequestException error)
        {
            Console.Error.WriteLine($"{Name} (emulated): the hub did not take the record: {error.Message}");
        }
    }
}
