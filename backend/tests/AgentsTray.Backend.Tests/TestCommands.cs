using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Installations.Freeze;
using AgentsTray.Core.Services.Launch.Commands;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Processes;

namespace AgentsTray.Backend.Tests;

/// <summary>A machine's terminal commands over a CLI and a user environment in a scratch home (nothing is run).</summary>
internal static class TestCommands
{
    public static MachineCommands For(string home, string? cli = null, IReadOnlyDictionary<string, string?>? environment = null)
    {
        return new MachineCommands(AgentsService.Default(), () => AgentVersionPrefs.None,
            new TrayCli(HostOs.Linux, cli ?? home + "/.local/lib/agents-tray/current/agents-tray-cli"), home,
            new FileUserEnvironment(Path.Combine(Path.GetTempPath(), "agents-tray-tests-no-environment.json")),
            environment ?? ProcessStartSpec.NoEnvironment);
    }
}
