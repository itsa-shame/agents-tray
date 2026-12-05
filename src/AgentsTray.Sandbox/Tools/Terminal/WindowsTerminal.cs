using AgentsTray.Sandbox.Hub;

namespace AgentsTray.Sandbox.Tools.Terminal;

/// <summary>
///     Plays Windows Terminal (<c>wt.exe</c>, first on the sandbox's PATH): takes the command line the app gives it —
///     <c>-w new|0 new-tab -d &lt;folder&gt; [--title …] &lt;program&gt; &lt;arguments…&gt;</c> — records it and starts the
///     program in that folder (<see cref="TerminalLaunch" />), and returns at once, like wt.exe does.
/// </summary>
public sealed class WindowsTerminal(IReadOnlyList<string> args, HubClient hub)
{
    public const string Name = "wt";

    public async Task<int> RunAsync()
    {
        using (hub)
        {
            var request = WtCommandLine.Parse(args);
            var record = TerminalLaunch.Record(Name, args, request.Folder, request.Program, request.Arguments);
            record["window"] = request.Window;
            record["title"] = request.Title;
            if (request.Program is null)
            {
                record["error"] = "no program to start";
                await TerminalLaunch.SinkAsync(hub, Name, record);
                return TerminalLaunch.BadCommandLine;
            }

            var started = TerminalLaunch.Start(Name, request.Program, request.Arguments, request.Folder);
            record["pid"] = started?.Id;
            await TerminalLaunch.SinkAsync(hub, Name, record);
            return started is null ? TerminalLaunch.BadCommandLine : 0;
        }
    }
}
