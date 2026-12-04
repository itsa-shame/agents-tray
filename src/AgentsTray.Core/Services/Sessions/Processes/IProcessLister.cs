using AgentsTray.Core.Services.Sessions.Models;

namespace AgentsTray.Core.Services.Sessions.Processes;

/// <summary>Lists the running processes with one of the given names (without .exe).</summary>
public interface IProcessLister
{
    IReadOnlyList<AgentProcess> List(IReadOnlyList<string> names);

    /// <summary>Also reads the asked environment variables of each process (<see cref="AgentProcess.Variables" />).</summary>
    IReadOnlyList<AgentProcess> List(IReadOnlyList<string> names, IReadOnlyCollection<string> variables)
    {
        return List(names);
    }
}