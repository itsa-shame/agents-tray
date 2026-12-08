using AgentsTray.Protocol;
using AgentsTray.Protocol.Models;

namespace AgentsTray.Cli.Runner;

/// <summary>
///     A runner that only attaches (Windows when its job object cannot be made, macOS and Linux when it leads no process
///     group): the backend knows the session runs, and focuses and stops it its own way.
/// </summary>
internal sealed class PortableRunnerPlatform : IRunnerPlatform
{
    public IReadOnlyList<string> Can => [];

    public bool Stopped => false;

    public string? Tty => null;

    public void Dispose()
    {
    }

    public RunnerFocusResult Focus(int pid)
    {
        throw Unsupported(RunnerProtocol.Focus);
    }

    public RunnerStopResult Stop(int pid, int spare)
    {
        throw Unsupported(RunnerProtocol.Stop);
    }

    private static BackendException Unsupported(string method)
    {
        return new BackendException(BackendErrorCode.InvalidArgument, $"This runner does not serve {method}.");
    }
}
