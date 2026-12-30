using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain.Machines;
using Xunit.Abstractions;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     A server set up when the app was Agents Tray (docs/traps.md, The old name): its record is found, a setup goes on
///     with its own user, folders and root helper, an update and a clean reach it under those names.
/// </summary>
[Trait("Needs", "Docker")]
public sealed class OldNameServerTests(ServerPackage package, ITestOutputHelper output) : IClassFixture<ServerPackage>
{
    private const string Old = "agents-tray";

    [Fact]
    public async Task An_older_server_is_repaired_updated_and_cleaned_under_its_own_names()
    {
        using var local = new TempDir();
        using var loggers = OutputLoggers.For(output);
        var key = TestKey.Create(local.Combine("keys"));
        var password = TestKey.NewPassword();
        await using var server = await SetupServer.StartAsync("debian:12-slim", password, SudoKind.Classic, key.PublicKey);
        await using var backend = await TestBackend.StartAsync(local, package.Archives, loggers);
        var driver = new SetupDriver(backend, server, password, output);
        await driver.TrustHostKeyAsync();
        await driver.ProbeOkAsync(SetupServer.Admin);
        var owner = (await File.ReadAllTextAsync(Path.Combine(backend.DataDir, "install-id"))).Trim();

        // What the older version's first root step left: this install's record in its own folder.
        await server.RunAsync(ServerNames.Old.Script(StepScripts.Step(StepScripts.Prepare, StepParameter.Owner(owner))));
        var probe = await driver.ProbeOkAsync(SetupServer.Admin);
        Assert.NotNull(probe.Existing);
        var machine = (await driver.SetUpAsync(probe.Session!, "Older server")).Machine!;

        Assert.Equal(Old, machine.Endpoint!.User);
        Assert.True(await server.HoldsAsync($"test -L /home/{Old}/.local/lib/{Old}/current/{Old}-cli"));
        Assert.True(await server.HoldsAsync($"test -x /usr/local/lib/{Old}-remote/{Old}-remote"));
        Assert.False(await server.HoldsAsync("getent passwd agents-toolkit"));

        var updated = await driver.UpdateAsync(machine.Id);
        Assert.Null(updated.Failure);
        Assert.Equal(Old, updated.Machine!.Endpoint!.User);

        var cleaned = await driver.CleanAsync(machine.Id, null, new CleanData(true, true, true));
        Assert.Null(cleaned.Failure);
        Assert.False(await server.HoldsAsync($"getent passwd {Old}"));
        Assert.False(await server.HoldsAsync($"test -e /usr/local/lib/{Old}-remote"));

        // Nothing of the older one is left: the next setup makes a server of today's names.
        var fresh = await driver.ProbeOkAsync(SetupServer.Admin);
        Assert.Null(fresh.Existing);
        Assert.Equal("agents-toolkit", (await driver.SetUpAsync(fresh.Session!, "New server")).Machine!.Endpoint!.User);
    }
}
