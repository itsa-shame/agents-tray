using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Installations.Freeze;
using AgentsToolkit.Core.Services.Launch.Commands;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Backend.Tests;

/// <summary>A machine's terminal commands over a CLI and a user environment in a scratch home (nothing is run).</summary>
internal static class TestCommands
{
    public static MachineCommands For(string home, string? cli = null, IReadOnlyDictionary<string, string?>? environment = null)
    {
        return new MachineCommands(AgentsService.Default(), () => AgentVersionPrefs.None,
            new TrayCli(HostOs.Linux, cli ?? home + "/.local/lib/agents-toolkit/current/agents-toolkit-cli"), home,
            new FileUserEnvironment(Path.Combine(Path.GetTempPath(), "agents-toolkit-tests-no-environment.json")),
            environment ?? ProcessStartSpec.NoEnvironment);
    }
}
