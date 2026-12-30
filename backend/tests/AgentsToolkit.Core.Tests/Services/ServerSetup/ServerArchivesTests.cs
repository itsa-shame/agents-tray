using AgentsToolkit.Core.Services.ServerSetup.Archives;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Core.Tests.Services.ServerSetup.Fakes;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup;

public sealed class ServerArchivesTests : IDisposable
{
    private readonly TempDir _dir = new();

    public void Dispose()
    {
        _dir.Dispose();
    }

    [Fact]
    public void The_archive_of_this_version_and_the_server_s_architecture_is_found()
    {
        var file = _dir.Combine("server", "agents-toolkit-server-0.10.0-linux-arm64.tar.gz");
        Directory.CreateDirectory(_dir.Combine("server"));
        File.WriteAllBytes(file, [1, 2, 3]);
        var archives = new ServerArchives(_dir.Combine("server"), "0.10.0");

        var found = archives.Find(ServerArchitecture.Arm64);

        Assert.Equal(new ServerArchive(file, "agents-toolkit-server-0.10.0-linux-arm64", 3), found);
        Assert.Null(archives.Find(ServerArchitecture.X64));
        Assert.Null(new ServerArchives(_dir.Combine("server"), "0.11.0").Find(ServerArchitecture.Arm64));
    }

    [Fact]
    public void A_missing_folder_has_no_archive()
    {
        Assert.Null(new ServerArchives(_dir.Combine("none"), "0.10.0").Find(ServerArchitecture.X64));
    }

    [Fact]
    public void Without_the_variable_the_archives_are_in_server_beside_the_backend()
    {
        if (Environment.GetEnvironmentVariable(ServerArchives.Variable) is { Length: > 0 }) return;

        Assert.Equal(Path.Combine("/opt/agents-toolkit", "server"), ServerArchives.DefaultFolder("/opt/agents-toolkit"));
    }

    [Fact]
    public void A_folder_the_variable_names_is_taken_as_it_is()
    {
        Directory.CreateDirectory(_dir.Combine("app", "server"));

        Assert.Equal(_dir.Combine("given"), ServerArchives.FolderFor(_dir.Combine("app"), _dir.Combine("given")));
        Assert.Equal(_dir.Combine("app", "server"), ServerArchives.FolderFor(_dir.Combine("app"), ""));
    }

    [Fact]
    public void In_the_macOS_bundle_the_archives_are_in_Resources_beside_the_helpers()
    {
        var helpers = _dir.Combine("Agents Toolkit.app", "Contents", "Helpers");
        var resources = _dir.Combine("Agents Toolkit.app", "Contents", "Resources", "server");
        Directory.CreateDirectory(helpers);
        Directory.CreateDirectory(resources);
        File.WriteAllBytes(Path.Combine(resources, "agents-toolkit-server-0.10.0-linux-x64.tar.gz"), [1, 2]);

        // The backend's AppContext.BaseDirectory ends with a separator.
        var folder = ServerArchives.FolderFor(helpers + Path.DirectorySeparatorChar, null);

        Assert.Equal(resources, folder);
        Assert.Equal(2, new ServerArchives(folder, "0.10.0").Find(ServerArchitecture.X64)?.Size);
    }

    [Fact]
    public void Server_beside_the_backend_wins_and_without_either_folder_it_is_the_one_named()
    {
        var helpers = _dir.Combine("Agents Toolkit.app", "Contents", "Helpers");
        Directory.CreateDirectory(helpers);

        Assert.Equal(Path.Combine(helpers, "server"), ServerArchives.FolderFor(helpers, null));

        Directory.CreateDirectory(_dir.Combine("Agents Toolkit.app", "Contents", "Resources", "server"));
        Directory.CreateDirectory(Path.Combine(helpers, "server"));

        Assert.Equal(Path.Combine(helpers, "server"), ServerArchives.FolderFor(helpers, null));
    }

    /// <summary>A Debug run from the IDE or a clone carries no server/: setup says so, typed, before anything runs.</summary>
    [Fact]
    public async Task A_setup_for_an_architecture_without_an_archive_fails_as_archiveMissing_before_any_step()
    {
        using var setup = new SetupFixture();
        var aarch64 = SetupFixture.Facts().Select(line => line.Replace("machine=x86_64", "machine=aarch64")).ToArray();
        setup.Ssh.Answer = call => call.Is(StepScripts.Probe) ? FakeSsh.Ok(aarch64) : setup.Healthy(call);
        var session = await setup.OpenSessionAsync();
        var calls = setup.Ssh.Calls.Count;

        var outcome = await setup.Service.SetUpAsync("run-1", session, setup.Request());

        var failure = Assert.IsType<SetupFailure>(outcome.Failure);
        Assert.Equal(SetupFailureReason.ArchiveMissing, failure.Reason);
        Assert.Equal(SetupStep.Upload, failure.Step);
        Assert.EndsWith(Path.Combine("server", "agents-toolkit-server-*-linux-arm64.tar.gz"), failure.Detail);
        Assert.Equal(calls, setup.Ssh.Calls.Count);
        Assert.Empty(setup.Store.Servers.Items);
    }

    [Fact]
    public void The_hash_is_the_file_s_sha256()
    {
        var file = _dir.Combine("a.tar.gz");
        File.WriteAllText(file, "abc");

        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", ServerArchives.Sha256Of(file));
    }
}
