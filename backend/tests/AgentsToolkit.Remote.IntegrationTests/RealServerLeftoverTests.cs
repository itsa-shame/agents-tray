using System.Runtime.Versioning;
using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Domain.Machines;
using Microsoft.Extensions.Logging;
using Xunit.Abstractions;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     A real machine a run left set up (it broke before its own clean): the server part is removed through the setup
///     login, as the clean dialog does for an install this computer has no record of, and checked gone. Runs only when
///     <see cref="Variable" /> is set beside <see cref="RealServer" />'s variables; a machine with no server part is
///     left as it is.
/// </summary>
[Trait("Needs", "Server")]
[Collection(ServerCollection.Name)]
[SupportedOSPlatform("windows")]
public sealed class RealServerLeftoverTests(ServerPackage package, ITestOutputHelper output)
{
    /// <summary>Set to any value to ask for the clean.</summary>
    public const string Variable = "AGENTS_TOOLKIT_TEST_SERVER_LEFTOVER";

    [Fact]
    public async Task A_server_part_a_broken_run_left_is_cleaned_through_the_setup_login()
    {
        if (!OperatingSystem.IsWindows()) return;

        using var log = RunLog.Open(output);
        using var loggers = OutputLoggers.For(log.AsOutput());
        using var server = RealServer.FromEnvironment(loggers.CreateLogger<RealServerLeftoverTests>());
        if (server is null || Environment.GetEnvironmentVariable(Variable) is not { Length: > 0 })
        {
            output.WriteLine($"{RealServer.AddressVariable} and {Variable} ask for no clean: nothing to do.");
            return;
        }

        using var local = new TempDir();
        await using var backend = await TestBackend.StartAsync(local, package.Archives, loggers);
        var driver = new SetupDriver(backend, server, server.Password, log.AsOutput());
        await driver.TrustHostKeyAsync();
        // The run that set it up is gone with its data folder: to this backend the install is another computer's, and
        // the probe says so while it still opens the session a clean needs.
        var probe = await log.StageAsync("probe", () => driver.ProbeAsync(server.Login));
        if (probe.Existing is null)
        {
            Assert.True(probe.Failure is null, $"the probe failed: {probe.Failure}");
            log.Line("the machine has no server part: nothing to clean");
            return;
        }

        log.Line($"found: {probe.Existing}");
        Assert.NotNull(probe.Session);
        var uid = (await server.RunAsync("id -u agents-toolkit 2>/dev/null || true")).Trim();
        var cleaned = await log.StageAsync("full clean through the setup login",
            () => driver.CleanAsync(null, probe.Session, CleanData.Everything));
        Assert.True(cleaned.Failure is null, $"the clean failed: {cleaned.Failure}");
        Assert.True(await server.JobsEndedAsync(), "the helper's job did not end");
        if (uid.Length > 0) await RealServerChecks.CheckGoneAsync(server, uid, log);
        var after = await log.StageAsync("probe the clean server", () => driver.ProbeOkAsync(server.Login));
        Assert.Null(after.Existing);
    }
}
