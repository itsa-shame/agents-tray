using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Domain.Machines;
using Xunit.Abstractions;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     The setup logins against a real sshd and sudo (docs/remote-agents/measurements/s1b-s6.md, A): a password with
///     sudo, a NOPASSWD rule, a key file with and without the sudo password, the user's own SSH configuration, a wrong
///     password, a login sudo refuses, a server without sudo, root, and an OS the tray does not set up. Each typed as the
///     backend's API reports it.
/// </summary>
[Trait("Needs", "Docker")]
public sealed class SetupLoginTests(ServerPackage package, ITestOutputHelper output) : IClassFixture<ServerPackage>
{
    [Fact]
    public async Task Each_login_is_told_apart_by_how_it_reaches_root_or_why_it_does_not()
    {
        using var local = new TempDir();
        using var loggers = OutputLoggers.For(output);
        var key = TestKey.Create(local.Combine("keys"));
        var password = TestKey.NewPassword();
        await using var server = await SetupServer.StartAsync("debian:12-slim", password, SudoKind.Classic, key.PublicKey);
        await using var backend = await TestBackend.StartAsync(local, package.Archives, loggers);
        var driver = new SetupDriver(backend, server, password, output);
        await driver.TrustHostKeyAsync();

        var wrong = await driver.ProbeAsync(SetupServer.Admin, passwordOverride: "not-" + password);
        Assert.Equal(SetupFailureReason.AuthenticationFailed, wrong.Failure?.Reason);
        Assert.Null(wrong.Session);

        var plain = await driver.ProbeAsync(SetupServer.Plain);
        Assert.Equal(SetupFailureReason.NotAllowed, plain.Failure?.Reason);
        Assert.Equal("debian", plain.OsId);

        var nopass = await driver.ProbeOkAsync(SetupServer.NoPass);
        Assert.Equal(RootAccess.SudoNoPassword, nopass.RootAccess);
        await backend.Client.Machines.EndSessionAsync(nopass.Session!);

        var root = await driver.ProbeOkAsync(SetupServer.Root);
        Assert.Equal(RootAccess.Root, root.RootAccess);
        await backend.Client.Machines.EndSessionAsync(root.Session!);

        var withKey = await driver.ProbeAsync(SetupServer.Admin, SetupAuth.KeyFile, key.PrivateKey);
        Assert.Equal(RootAccess.SudoPassword, withKey.RootAccess);
        Assert.NotNull(withKey.Session);
        await backend.Client.Machines.EndSessionAsync(withKey.Session!);

        var keyAlone = await driver.ProbeAsync(SetupServer.Admin, SetupAuth.KeyFile, key.PrivateKey, withPassword: false);
        Assert.Equal(SetupFailureReason.SudoPasswordNeeded, keyAlone.Failure?.Reason);

        var keyWrongSudo = await driver.ProbeAsync(SetupServer.Admin, SetupAuth.KeyFile, key.PrivateKey,
            passwordOverride: "not-" + password);
        Assert.Equal(SetupFailureReason.WrongPassword, keyWrongSudo.Failure?.Reason);

        // As in the user's own SSH configuration: the tray's configuration includes it, and it names the key.
        await File.WriteAllTextAsync(local.Combine("home", ".ssh", "config"),
            $"Host {server.Address}\n    IdentityFile {key.PrivateKey.Replace('\\', '/')}\n    IdentitiesOnly yes\n");
        var configured = await driver.ProbeAsync(SetupServer.Admin, SetupAuth.SshConfig);
        Assert.Equal(RootAccess.SudoPassword, configured.RootAccess);
        await backend.Client.Machines.EndSessionAsync(configured.Session!);

        await server.RunAsync("sed -i 's/^VERSION_ID=.*/VERSION_ID=\"11\"/' /etc/os-release");
        var old = await driver.ProbeAsync(SetupServer.Admin);
        Assert.Equal(SetupFailureReason.UnsupportedOs, old.Failure?.Reason);
        Assert.NotNull(old.Session); // a session still, for a clean of what may be there
        Assert.Equal(SetupFailureReason.UnsupportedOs,
            (await driver.SetUpAsync(old.Session!, "Old server")).Failure?.Reason);
    }

    [Fact]
    public async Task A_server_without_sudo_is_set_up_by_root_and_cleaned_back_with_the_sudo_it_got()
    {
        using var local = new TempDir();
        using var loggers = OutputLoggers.For(output);
        var key = TestKey.Create(local.Combine("keys"));
        var password = TestKey.NewPassword();
        await using var server = await SetupServer.StartAsync("debian:12-slim", password, SudoKind.None, key.PublicKey);
        await using var backend = await TestBackend.StartAsync(local, package.Archives, loggers);
        var driver = new SetupDriver(backend, server, password, output);
        var first = await ServerSnapshot.TakeAsync(server);
        await driver.TrustHostKeyAsync();

        var noSudo = await driver.ProbeAsync(SetupServer.Admin);
        Assert.Equal(SetupFailureReason.SudoMissing, noSudo.Failure?.Reason);

        var root = await driver.ProbeOkAsync(SetupServer.Root);
        Assert.Contains("sudo", root.MissingPackages);
        var setUp = await driver.SetUpAsync(root.Session!, "Root server");
        Assert.Null(setUp.Failure);
        Assert.True(await server.HoldsAsync("command -v sudo"));

        // The service user's rule works with the sudo setup added; a full clean takes that sudo too.
        var cleaned = await driver.CleanAsync(setUp.Machine!.Id, null, CleanData.Everything);
        Assert.Null(cleaned.Failure);
        Assert.Empty(cleaned.KeptPackages);
        Assert.True(await server.JobsEndedAsync(), "the helper's job did not end");
        var last = await ServerSnapshot.TakeAsync(server);
        output.WriteLine("versions apt raised: " + string.Join(", ", last.VersionsAgainst(first)));
        var difference = last.Against(first);
        Assert.True(difference.Count == 0, "the server differs from its first state:\n" + string.Join("\n", difference));
        Assert.True(await ServerSnapshot.BackupsNameNoServiceUser(server));
    }
}
