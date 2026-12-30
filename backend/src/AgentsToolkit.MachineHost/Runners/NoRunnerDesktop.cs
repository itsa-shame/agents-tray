using AgentsToolkit.Core.Services.Launch;

namespace AgentsToolkit.MachineHost.Runners;

/// <summary>A machine without a desktop (a server): no terminal window to close, no IDE to ask.</summary>
public sealed class NoRunnerDesktop : IRunnerDesktop
{
    public void CloseTerminalWhenDone(string tty)
    {
    }

    public Task<bool> FocusInIdeAsync(string launchId)
    {
        return Task.FromResult(false);
    }

    public Task<bool> CloseInIdeAsync(string launchId)
    {
        return Task.FromResult(false);
    }
}
