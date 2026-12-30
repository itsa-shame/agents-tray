using AgentsToolkit.Core.Services.ServerSetup.Abstractions;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config.Machines;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Machines;

/// <summary>
///     The stored servers in the settings (config's machines): a setup saves one, a clean or a remove forgets it with
///     its folder mappings and every local choice about it (its tiles' looks, launch methods, pins, a default subscription
///     of it). Saved, then published (<see cref="AppState.Changed" />: the SSH configuration follows, and
///     <see cref="MachinesWatch" /> tells the clients). A run ends off the connection's thread, so changes are taken one
///     at a time here.
/// </summary>
public sealed class MachineStore(AppState state, ILogger<MachineStore> logger) : IMachineStore
{
    public StoredMachines Servers => state.Config.Machines;

    private readonly Lock _gate = new();

    public void Save(Machine server)
    {
        lock (_gate)
        {
            var config = state.Config;
            state.UpdateConfig(config with { Machines = config.Machines.With(server) });
        }

        logger.LogInformation("machines: stored the server {Id} (build {Build})", server.Id, server.KnownBuild ?? "?");
    }

    public bool Remove(string id)
    {
        lock (_gate)
        {
            var config = state.Config;
            if (config.Machines.Find(id) is null) return false;

            state.UpdateConfig(config with
            {
                Machines = config.Machines.Without(id),
                FolderMappings = config.FolderMappings.WithoutMachine(id),
                Tiles = config.Tiles.Where((key, _) => !SubscriptionKeys.IsOn(key, id)),
                LaunchMethods = config.LaunchMethods.WithoutMachine(id),
                Browsers = config.Browsers.WithoutMachine(id),
                PinnedSessions = config.PinnedSessions.WithoutMachine(id)
            });
            var accounts = state.Accounts.WithoutDefaultsOn(id);
            if (accounts != state.Accounts) state.UpdateAccounts(accounts);
        }

        logger.LogInformation("machines: forgot the server {Id}", id);
        return true;
    }
}
