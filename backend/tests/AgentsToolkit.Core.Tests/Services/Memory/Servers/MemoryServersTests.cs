using System.Runtime.InteropServices;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Core.Services.Memory.Servers;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Tests.Services.Memory.Servers;

/// <summary>What this computer does for a server's link to its store: the port, the key, the project's name, the upload.</summary>
public sealed class MemoryServersTests
{
    private const string Added =
        """{ "credential": { "id": "11111111-2222-4333-8444-555555555555", "label": "agents-toolkit" }, "token": "aim_0000000000000000" }""";

    private static MemoryFiles Files(TempDir temp)
    {
        return new MemoryFiles(temp.Combine("memory"), MemoryRelease.For(HostOs.Linux, Architecture.X64)!);
    }

    [Fact]
    public void A_server_keeps_its_port_until_another_is_asked_for_and_the_file_never_holds_a_key()
    {
        using var temp = new TempDir();
        var file = temp.Combine("memory", MemoryServersFile.FileName);
        var servers = new MemoryServersFile(file);

        var port = servers.PortOf("build-box");
        var other = servers.PortOf("lab");

        Assert.InRange(port, 20_000, 32_000);
        Assert.Equal(port, servers.PortOf("build-box"));
        Assert.Equal(port, new MemoryServersFile(file).PortOf("build-box"));
        var next = servers.NextPortOf("build-box");
        Assert.NotEqual(port, next);
        Assert.Equal(next, servers.PortOf("build-box"));
        Assert.Equal(other, servers.PortOf("lab"));

        Assert.Null(servers.CredentialOf("build-box"));
        servers.SetCredential("build-box", "11111111-2222-4333-8444-555555555555");
        Assert.Equal("11111111-2222-4333-8444-555555555555", new MemoryServersFile(file).CredentialOf("build-box"));
        Assert.Equal(next, servers.PortOf("build-box"));
        servers.SetCredential("build-box", null);
        Assert.Null(servers.CredentialOf("build-box"));

        servers.Remove("build-box");
        Assert.DoesNotContain("build-box", File.ReadAllText(file));
        Assert.Contains("lab", File.ReadAllText(file));
    }

    [Fact]
    public void A_file_that_is_not_json_starts_anew()
    {
        using var temp = new TempDir();
        var file = temp.Write(Path.Combine("memory", MemoryServersFile.FileName), "{ broken");

        Assert.InRange(new MemoryServersFile(file).PortOf("build-box"), 20_000, 32_000);
    }

    [Fact]
    public void A_key_is_issued_to_the_machine_s_user_by_the_store_s_program_inside_the_tray_s_folders()
    {
        using var temp = new TempDir();
        var files = Files(temp);
        var runner = new FakeRunner((spec, _) => spec.Arguments.Contains("add-human")
            ? new CommandResult(1, "", "Error: the username is taken")
            : FakeRunner.Ok(Added));

        var key = new MemoryKeys(files, runner).Issue("Build Box/1");

        Assert.Equal("11111111-2222-4333-8444-555555555555", key.CredentialId);
        Assert.Equal("aim_0000000000000000", key.Token);
        Assert.DoesNotContain("aim_", key.ToString());
        Assert.Equal(
            ["--data-dir", files.DataDir, "user", "add-human", "--username", "agents-tray-build-box-1", "--json"],
            runner.Calls[0].Spec.Arguments);
        Assert.Equal(
        [
            "--data-dir", files.DataDir, "api-key", "add", "--username", "agents-tray-build-box-1", "--label",
            "agents-toolkit", "--json"
        ], runner.Calls[1].Spec.Arguments);
        Assert.All(runner.Calls, call =>
        {
            Assert.Equal(files.Executable, call.Spec.FileName);
            Assert.Equal(files.HomeDir, call.Spec.Environment[MemoryVariables.Home]);
            Assert.Null(call.Spec.Environment[MemoryVariables.AuthToken]);
        });
    }

    [Fact]
    public void A_refused_key_is_an_error_that_never_carries_a_key()
    {
        using var temp = new TempDir();
        var runner = new FakeRunner((_, _) =>
            new CommandResult(1, "", "Error: the store is not running\nleaked aim_0000000000000000\n"));

        var error = Assert.Throws<MemoryException>(() => new MemoryKeys(Files(temp), runner).Issue("build-box"));

        Assert.Contains("the store is not running", error.Message);
        Assert.DoesNotContain("aim_", error.Message);
        Assert.Throws<MemoryException>(() =>
            new MemoryKeys(Files(temp), new FakeRunner((_, _) => FakeRunner.Ok("{}"))).Issue("build-box"));
    }

    [Fact]
    public void A_key_is_revoked_by_its_id_without_a_question()
    {
        using var temp = new TempDir();
        var files = Files(temp);
        var runner = new FakeRunner((_, _) => FakeRunner.Ok());

        new MemoryKeys(files, runner).Revoke("11111111-2222-4333-8444-555555555555");

        Assert.Equal(
            ["--data-dir", files.DataDir, "api-key", "revoke", "11111111-2222-4333-8444-555555555555", "--yes"],
            Assert.Single(runner.Calls).Spec.Arguments);
    }

    [Theory]
    [InlineData("""{"marker_present":true,"scope":{"workspace":"team","project":"portal","project_src":"marker"}}""", "portal")]
    [InlineData("""{"scope":{"project":null,"identity":"github.com/acme/api","identity_src":"git_remote"}}""", "acme-api")]
    [InlineData("""{"scope":{"project":null,"identity":"gitlab.example.com/group/sub/repo"}}""", "group-sub-repo")]
    [InlineData("""{"scope":{"workspace":null,"project":null,"identity":null}}""", "site")]
    [InlineData("a line of the program's log\n{\"scope\":{\"identity\":\"github.com/acme/web_site\"}}\n", "acme-web_site")]
    [InlineData("not json at all", "site")]
    [InlineData("", "site")]
    public void A_folder_s_project_is_the_marker_s_or_the_remote_s_repository_or_the_folder_s_name(string output,
        string expected)
    {
        Assert.Equal(expected, MemoryProjectNames.FromCheck(output, "site"));
    }

    [Fact]
    public void The_store_s_program_is_asked_in_the_folder_without_the_tray_s_home_for_it()
    {
        using var temp = new TempDir();
        var files = Files(temp);
        var folder = temp.Combine("Projects", "site");
        Directory.CreateDirectory(folder);
        var runner = new FakeRunner((_, _) =>
            FakeRunner.Ok("""{"scope":{"project":null,"identity":"github.com/acme/site"}}"""));

        var name = new MemoryProjectNames(files, runner).Of(folder + Path.DirectorySeparatorChar);

        Assert.Equal("acme-site", name);
        var (spec, input) = Assert.Single(runner.Calls);
        Assert.Equal(folder + Path.DirectorySeparatorChar, spec.WorkingDirectory);
        Assert.Equal(
            ["--data-dir", files.DataDir, "hook", "--event", "session-start", "--agent", "claude-code", "--check-capture"],
            spec.Arguments);
        Assert.Empty(spec.Environment);
        Assert.Contains("\"cwd\"", input);
        Assert.Equal("site", new MemoryProjectNames(files, new FakeRunner((_, _) => CommandResult.NotStarted("no program")))
            .Of(folder));
    }

    [Fact]
    public void The_archive_goes_to_the_server_with_its_size_hash_and_name_and_the_folder_it_was_kept_in_comes_back()
    {
        var archive = MemoryRelease.For(HostOs.Linux, Architecture.Arm64)!;

        var command = MemoryUploadCommand.For(archive);

        Assert.StartsWith("exec sh -c '", command.Text);
        Assert.EndsWith($" agents-toolkit-memory-upload {archive.Bytes} {archive.Sha256} '{archive.FileName}'", command.Text);
        Assert.Contains("sha256sum", command.Text);
        Assert.Equal("/home/agents-toolkit/.cache/agents-toolkit/memory",
            MemoryUploadCommand.StagedFolder(["agents-toolkit-staged:/home/agents-toolkit/.cache/agents-toolkit/memory "]));
        Assert.Null(MemoryUploadCommand.StagedFolder(["agents-toolkit-refused: damaged"]));
        Assert.Throws<ArgumentException>(() => MemoryUploadCommand.For(archive with { FileName = "a b;rm -rf" }));
    }

    [Fact]
    public void The_relay_can_carry_a_loopback_forward_that_does_not_end_it_when_refused()
    {
        var spec = SshCommandLine.Batch("/usr/bin/ssh", new SshTarget("/home/user/config", "agents-tray-build"),
            RemoteCommand.Exec(ServerNames.Current.Cli, ServerLayout.RelayCommand), new RelayForward(24680, 49374));

        Assert.Equal(
        [
            "-F", "/home/user/config", "-T", "-o", "BatchMode=yes", "-o", "ExitOnForwardFailure=no", "-R",
            "127.0.0.1:24680:127.0.0.1:49374", "agents-tray-build", "--",
            "exec '.local/lib/agents-toolkit/current/agents-toolkit-cli' 'relay'"
        ], spec.Arguments);
    }
}
