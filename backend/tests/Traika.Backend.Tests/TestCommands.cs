using Traika.Core.Platform;
using Traika.Core.Services.Agents;
using Traika.Core.Services.Installations.Freeze;
using Traika.Core.Services.Launch.Commands;
using Traika.Core.Services.Launch.Models;
using Traika.Domain.Config;
using Traika.Domain.Processes;

namespace Traika.Backend.Tests;

/// <summary>A machine's terminal commands over a CLI and a user environment in a scratch home (nothing is run).</summary>
internal static class TestCommands
{
    public static MachineCommands For(string home, string? cli = null, IReadOnlyDictionary<string, string?>? environment = null)
    {
        return new MachineCommands(AgentsService.Default(), () => AgentVersionPrefs.None,
            new TrayCli(HostOs.Linux, cli ?? home + "/.local/lib/traika/current/traika-cli"), home,
            new FileUserEnvironment(Path.Combine(Path.GetTempPath(), "traika-tests-no-environment.json")),
            environment ?? ProcessStartSpec.NoEnvironment);
    }
}
