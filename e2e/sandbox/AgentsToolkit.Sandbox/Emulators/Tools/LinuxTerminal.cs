using AgentsToolkit.Sandbox.Services.Terminal;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Emulators.Tools;

/// <summary>
///     Plays <c>xdg-terminal-exec</c>, the freedesktop launcher of the default terminal, which the app prefers on Linux
///     when it is on PATH (first in the sandbox's <c>bin</c>): <c>xdg-terminal-exec &lt;program&gt; &lt;arguments…&gt;</c>,
///     started in the folder the command runs in. It records the command and starts the program there
///     (<see cref="TerminalLaunch" />), and returns at once, as the launcher does once the terminal is up.
/// </summary>
public sealed class LinuxTerminal(EmulatorContext context) : IEmulator
{
    public const string Name = "xdg-terminal-exec";

    private readonly TerminalLaunch _launch = new(context.Hub, context.Logs.CreateLogger<TerminalLaunch>());

    public async Task<int> RunAsync()
    {
        var args = context.Args;
        var folder = Environment.CurrentDirectory;
        var program = args.Count > 0 ? args[0] : null;
        var arguments = args.Skip(1).ToList();
        var record = TerminalLaunch.Record(Name, args, folder, program, arguments);
        if (program is null)
        {
            record["error"] = "no program to start";
            await _launch.SinkAsync(Name, record);
            return TerminalLaunch.BadCommandLine;
        }

        var started = _launch.Start(Name, program, arguments, folder);
        record["pid"] = started?.Id;
        await _launch.SinkAsync(Name, record);
        return started is null ? TerminalLaunch.BadCommandLine : 0;
    }
}
