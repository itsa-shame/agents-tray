using AgentsTray.Domain.Config.Machines;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Api;

/// <summary>The machines API: this computer, by <paramref name="localName" />, then the servers the settings store.</summary>
public sealed class MachinesApi(string localName, Func<StoredMachines> machines) : IMachinesApi
{
    public Task<IReadOnlyList<Machine>> ListAsync(CancellationToken cancel = default)
    {
        return Task.FromResult<IReadOnlyList<Machine>>([Machine.Local(localName), .. machines().Items]);
    }
}
