using AgentsToolkit.Sandbox.Services.Terminal;
using AgentsToolkit.Sandbox.Services.Terminal.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Emulators.Tools;

/// <summary>
///     Plays Windows Terminal (<c>wt.exe</c>, first on the sandbox's PATH): takes the command line the app gives it —
///     <c>-w new|0 new-tab -d &lt;folder&gt; [--title …] &lt;program&gt; &lt;arguments…&gt;</c> — records it and starts the
///     program in that folder (<see cref="TerminalLaunch" />), and returns at once, like wt.exe does.
/// </summary>
public sealed class WindowsTerminal(EmulatorContext context) : IEmulator
{
    public const string Name = "wt";

    private readonly TerminalLaunch _launch = new(context.Hub, context.Logs.CreateLogger<TerminalLaunch>());

    public async Task<int> RunAsync()
    {
        var request = WtCommandLine.Parse(context.Args);
        var record = TerminalLaunch.Record(Name, context.Args, request.Folder, request.Program, request.Arguments);
        record["window"] = request.Window;
        record["title"] = request.Title;
        if (request.Program is null)
        {
            record["error"] = "no program to start";
            await _launch.SinkAsync(Name, record);
            return TerminalLaunch.BadCommandLine;
        }

        var started = _launch.Start(Name, request.Program, request.Arguments, request.Folder);
        record["pid"] = started?.Id;
        await _launch.SinkAsync(Name, record);
        return started is null ? TerminalLaunch.BadCommandLine : 0;
    }
}
