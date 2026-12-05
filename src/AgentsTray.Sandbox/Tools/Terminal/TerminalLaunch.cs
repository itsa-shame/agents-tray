using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json.Nodes;
using AgentsTray.Sandbox.Hub;

namespace AgentsTray.Sandbox.Tools.Terminal;

/// <summary>
///     What every terminal stand-in does with the command it is given: records it in the hub's <c>terminal</c> sink
///     (<c>folder</c>, <c>program</c>, <c>arguments</c> as the specs read them, plus the stand-in's own details) and
///     starts the program in that folder with the app's environment, no window, and its input closed at once — nobody
///     types in that terminal, so a command that waits for Enter at its end sees it pressed.
/// </summary>
public static class TerminalLaunch
{
    public const int BadCommandLine = 2;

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

    /// <summary>Starts the program with its input closed; null (the reason on stderr) when it cannot start.</summary>
    public static Process? Start(string terminal, string program, IReadOnlyList<string> arguments, string? folder)
    {
        var info = new ProcessStartInfo(program)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            WorkingDirectory = folder ?? Environment.CurrentDirectory
        };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);

        try
        {
            var process = Process.Start(info);
            process?.StandardInput.Close();
            return process;
        }
        catch (Exception error) when (error is Win32Exception or DirectoryNotFoundException)
        {
            Console.Error.WriteLine($"{terminal} (emulated): could not start {program}: {error.Message}");
            return null;
        }
    }

    /// <summary>Hands the record to the hub; a hub that is gone costs only the record.</summary>
    public static async Task SinkAsync(HubClient hub, string terminal, JsonObject record)
    {
        try
        {
            await hub.SinkAsync("terminal", record);
        }
        catch (HttpRequestException error)
        {
            Console.Error.WriteLine($"{terminal} (emulated): the hub did not take the record: {error.Message}");
        }
    }

    private static JsonArray Json(IEnumerable<string> items)
    {
        return new JsonArray(items.Select(item => (JsonNode?)item).ToArray());
    }
}
