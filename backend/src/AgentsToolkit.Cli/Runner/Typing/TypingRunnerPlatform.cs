using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Cli.Runner.Typing;

/// <summary>A runner's platform whose session stands on a console the runner can type into (macOS, Linux: its pseudo terminal).</summary>
internal sealed class TypingRunnerPlatform(IRunnerPlatform system, IRunnerConsole console) : IRunnerPlatform
{
    public IReadOnlyList<string> Can { get; } = [.. system.Can, RunnerProtocol.CanType];

    public bool Stopped => system.Stopped;

    public bool CloseWindowAsked => system.CloseWindowAsked;

    public string? Tty => system.Tty;

    private readonly PromptTyping _typing = new(console);

    public void Dispose()
    {
        system.Dispose();
    }

    public RunnerFocusResult Focus(int pid)
    {
        return system.Focus(pid);
    }

    public RunnerStopResult Stop(int pid, int spare, bool closeWindow)
    {
        return system.Stop(pid, spare, closeWindow);
    }

    public RunnerTypeResult Type(string text, bool secondUnfolds, bool send)
    {
        return _typing.Type(text, secondUnfolds, send);
    }

    public void CloseWindow()
    {
        system.CloseWindow();
    }
}
