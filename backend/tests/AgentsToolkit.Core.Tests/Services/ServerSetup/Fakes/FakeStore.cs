using AgentsToolkit.Core.Services.ServerSetup.Abstractions;
using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup.Fakes;

/// <summary>The stored servers in memory.</summary>
internal sealed class FakeStore : IMachineStore
{
    public StoredMachines Servers { get; private set; } = StoredMachines.None;

    public void Save(Machine server)
    {
        Servers = Servers.With(server);
    }

    public bool Remove(string id)
    {
        var had = Servers.Find(id) is not null;
        Servers = Servers.Without(id);
        return had;
    }
}
