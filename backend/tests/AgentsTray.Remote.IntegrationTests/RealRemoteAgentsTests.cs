using AgentsTray.Cli.Tests;
using AgentsTray.Domain.Agents;
using Microsoft.Extensions.Logging;
using Xunit.Abstractions;

namespace AgentsTray.Remote.IntegrationTests;

/// <summary>
///     Stage R4 on a real machine (docs/remote-agents/PLAN.md), named by <see cref="RealServer" />'s variables (without
///     them the test does nothing): set up with the three agents by their vendors' installers, then through the local
///     backend's API the server's data merged, its installs and its own version lists, a real switch of Claude Code and a
///     freeze, and the terminals of setup-token and the sign-ins run up to where a person would act (what they show is
///     logged; nothing signs in). Cleaned fully at the end; the machine is left as it was (only lines that are none of
///     the tray's may differ).
/// </summary>
[Trait("Needs", "Server")]
[Collection(ServerCollection.Name)]
public sealed class RealRemoteAgentsTests(ServerPackage package, ITestOutputHelper output)
{
    [Fact]
    public async Task A_real_server_s_clis_and_data_come_through_the_local_backend()
    {
        using var log = RunLog.Open(output);
        using var loggers = OutputLoggers.For(log.AsOutput());
        using var server = RealServer.FromEnvironment(loggers.CreateLogger<RealRemoteAgentsTests>());
        if (server is null)
        {
            output.WriteLine($"{RealServer.AddressVariable} and the other variables name no server: nothing to do.");
            return;
        }

        using var local = new TempDir();
        await using var backend = await TestBackend.StartAsync(local, package.Archives, loggers);
        var run = await RealRun.StartAsync(server, backend, local, loggers, log,
            [AgentKind.Claude, AgentKind.Codex, AgentKind.Antigravity]);

        var (key, probe) = await log.StageAsync("host key, key, probe", run.ProbeAsync);
        var machine = await log.StageAsync("setUp with the three agents", () => run.SetUpAsync(probe, key, false));
        try
        {
            await log.StageAsync("connected and merged", () => run.MergedAsync(machine));
            await log.StageAsync("CLI Control on the server", () => run.CliControlAsync(machine));
            await log.StageAsync("terminals up to a person", () => run.TerminalsUpToAPersonAsync(machine));
        }
        finally
        {
            // A stage that failed still leaves the machine as it was found.
            await log.StageAsync("full clean through the helper", () => run.FullCleanThroughHelperAsync(machine, key));
        }
    }
}
