using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Core.Services.ServerSetup.Abstractions;

/// <summary>The stored servers (the settings' machines), which a setup adds to and a clean or a remove takes from.</summary>
public interface IMachineStore
{
    StoredMachines Servers { get; }

    /// <summary>The server stored (in place of the one with its id); saved, then published.</summary>
    /// <exception cref="IOException">The change could not be saved.</exception>
    void Save(Machine server);

    /// <summary>The server and its folder mappings forgotten; false when none had that id.</summary>
    /// <exception cref="IOException">The change could not be saved.</exception>
    bool Remove(string id);
}
