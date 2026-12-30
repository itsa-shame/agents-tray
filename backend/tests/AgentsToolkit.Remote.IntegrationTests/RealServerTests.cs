using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Machines;
using Microsoft.Extensions.Logging;
using Xunit.Abstractions;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     Stage R3's done-when on a real machine (docs/remote-agents/PLAN.md): a Debian or Ubuntu machine with systemd and
///     logind, named by <see cref="RealServer" />'s variables (without them the test does nothing), set up from address +
///     login + password through the backend's API, checked, updated and cleaned back to its first state; on the way what
///     only a real system shows: linger, the root jobs as transient system units outside every login session, the
///     service user's jobs in its own manager, a step whose local ssh is killed or whose login session is terminated
///     following its job, and the deferred removal of the account after a clean from its own session. With
///     <c>AGENTS_TOOLKIT_TEST_AGENTS=1</c> the three agents are installed by their vendors' installers (about 1.1 GB). The
///     machine is left as it was: only lines that are none of the tray's may differ (a desktop's own churn), and the
///     test prints them for a person to read.
/// </summary>
[Trait("Needs", "Server")]
[Collection(ServerCollection.Name)]
public sealed class RealServerTests(ServerPackage package, ITestOutputHelper output)
{
    [Fact]
    public async Task A_real_server_is_set_up_updated_and_cleaned_back_to_its_first_state()
    {
        using var log = RunLog.Open(output);
        using var loggers = OutputLoggers.For(log.AsOutput());
        using var server = RealServer.FromEnvironment(loggers.CreateLogger<RealServerTests>());
        if (server is null)
        {
            output.WriteLine($"{RealServer.AddressVariable} and the other variables name no server: nothing to do.");
            return;
        }

        using var local = new TempDir();
        await using var backend = await TestBackend.StartAsync(local, package.Archives, loggers);
        AgentKind[] agents = Environment.GetEnvironmentVariable(SetupRecoveryTests.AgentsVariable) == "1"
            ? [AgentKind.Claude, AgentKind.Codex, AgentKind.Antigravity]
            : [];
        var run = await RealRun.StartAsync(server, backend, local, loggers, log, agents);

        var (key, probe) = await log.StageAsync("host key, key, probe", run.ProbeAsync);
        var machine = await log.StageAsync("setUp", () => run.SetUpAsync(probe, key, false));
        await log.StageAsync("verify as the service user and through relay", () => run.VerifyAsync(machine, key));
        await log.StageAsync("update from an older-looking build", () => run.UpdateAsync(machine));
        await log.StageAsync("partial clean (sign-ins kept)", () => run.PartialCleanAsync(machine));

        var again = await log.StageAsync("probe the cleaned record", () => run.ProbeAgainAsync(ExistingInstallKind.Incomplete));
        machine = await log.StageAsync("setUp again, its sessions cut", () => run.SetUpAsync(again, key, true));
        await log.StageAsync("full clean through the helper", () => run.FullCleanThroughHelperAsync(machine, key));

        var fresh = await log.StageAsync("probe the clean server", () => run.ProbeAgainAsync(null));
        await log.StageAsync("setUp without agents", () => run.SetUpBareAsync(fresh, key));
        var current = await log.StageAsync("probe the set-up server", () => run.ProbeAgainAsync(ExistingInstallKind.Current));
        await log.StageAsync("full clean through the setup login", () => run.FullCleanThroughSessionAsync(current));
    }
}
