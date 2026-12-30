using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.Agents.Models;

/// <summary>
///     What an agent reads from the machine it runs on: the OS, the folders its executable may be in besides PATH, and
///     PATH (read once: a process's PATH does not change while it runs).
/// </summary>
public sealed record AgentMachine(HostOs Os, LocatorFolders Folders, string? PathVariable)
{
    public static AgentMachine Current()
    {
        return new AgentMachine(Host.Current, LocatorFolders.Default(), Environment.GetEnvironmentVariable("PATH"));
    }
}