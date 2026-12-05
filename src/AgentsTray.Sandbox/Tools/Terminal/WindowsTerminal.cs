using System.Diagnostics;
using System.Text.Json.Nodes;
using AgentsTray.Sandbox.Hub;

namespace AgentsTray.Sandbox.Tools.Terminal;

/// <summary>
///     Plays Windows Terminal (<c>wt.exe</c>, first on the sandbox's PATH): takes the command line the app gives it —
///     <c>-w new|0 new-tab -d &lt;folder&gt; [--title …] &lt;program&gt; &lt;arguments…&gt;</c> — records it in the hub's
///     sink, starts the program in that folder with the app's environment and no window, and returns at once, like
///     wt.exe does. Nobody types in that terminal: the program's input is closed at once, so a command that waits for
///     Enter at its end (the CLI's switch, install and uninstall) sees it pressed.
/// </summary>
public sealed class WindowsTerminal(IReadOnlyList<string> args, HubClient hub)
{
    public const int BadCommandLine = 2;

    public async Task<int> RunAsync()
    {
        using (hub)
        {
            var request = WtCommandLine.Parse(args);
            var record = new JsonObject
            {
                ["terminal"] = "wt",
                ["args"] = new JsonArray(args.Select(arg => (JsonNode?)arg).ToArray()),
                ["window"] = request.Window,
                ["folder"] = request.Folder,
                ["title"] = request.Title,
                ["program"] = request.Program,
                ["arguments"] = new JsonArray(request.Arguments.Select(arg => (JsonNode?)arg).ToArray())
            };
            if (request.Program is null)
            {
                record["error"] = "no program to start";
                await TrySinkAsync(record);
                return BadCommandLine;
            }

            var started = Start(request);
            record["pid"] = started?.Id;
            await TrySinkAsync(record);
            return started is null ? BadCommandLine : 0;
        }
    }

    private static Process? Start(WtCommandLine request)
    {
        var info = new ProcessStartInfo(request.Program!)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            WorkingDirectory = request.Folder ?? Environment.CurrentDirectory
        };
        foreach (var argument in request.Arguments) info.ArgumentList.Add(argument);

        try
        {
            var process = Process.Start(info);
            process?.StandardInput.Close();
            return process;
        }
        catch (System.ComponentModel.Win32Exception error)
        {
            Console.Error.WriteLine($"wt (emulated): could not start {request.Program}: {error.Message}");
            return null;
        }
    }

    private async Task TrySinkAsync(JsonObject record)
    {
        try
        {
            await hub.SinkAsync("terminal", record);
        }
        catch (HttpRequestException error)
        {
            Console.Error.WriteLine($"wt (emulated): the hub did not take the record: {error.Message}");
        }
    }
}
