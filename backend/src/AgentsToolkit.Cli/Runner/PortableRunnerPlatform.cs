using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Cli.Runner;

/// <summary>
///     A runner that only attaches (Windows when its job object cannot be made, macOS and Linux when it leads no process
///     group): the backend knows the session runs, and focuses and stops it its own way.
/// </summary>
internal sealed class PortableRunnerPlatform : IRunnerPlatform
{
    public IReadOnlyList<string> Can => [];

    public bool Stopped => false;

    public bool CloseWindowAsked => false;

    public string? Tty => null;

    public void CloseWindow()
    {
    }

    public void Dispose()
    {
    }

    public RunnerFocusResult Focus(int pid)
    {
        throw Unsupported(RunnerProtocol.Focus);
    }

    public RunnerStopResult Stop(int pid, int spare, bool closeWindow)
    {
        throw Unsupported(RunnerProtocol.Stop);
    }

    public RunnerTypeResult Type(string text, bool secondUnfolds, bool send)
    {
        throw Unsupported(RunnerProtocol.Type);
    }

    private static BackendException Unsupported(string method)
    {
        return new BackendException(BackendErrorCode.InvalidArgument, $"This runner does not serve {method}.");
    }
}
