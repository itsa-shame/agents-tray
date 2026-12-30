using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.Core.Services.Memory.Models;

/// <summary>The shared memory's store could not be made ready; the message is the store's or the system's text.</summary>
public sealed class MemoryException(MemoryProblem problem, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public MemoryProblem Problem { get; } = problem;
}
