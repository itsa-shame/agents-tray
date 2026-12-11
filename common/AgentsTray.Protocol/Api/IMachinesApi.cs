using AgentsTray.Domain.Config.Machines;

namespace AgentsTray.Protocol.Api;

/// <summary>
///     The machines agents run on: this computer and the servers added in the settings. What belongs to a machine carries
///     its id, and a call about it names it; an absent id is this computer.
/// </summary>
public interface IMachinesApi
{
    /// <summary>This computer first, then the stored servers in the order they were added.</summary>
    Task<IReadOnlyList<Machine>> ListAsync(CancellationToken cancel = default);
}
