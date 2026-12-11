using AgentsTray.Core.Services.ServerSetup.Archives;
using AgentsTray.Domain.Machines;

namespace AgentsTray.Core.Tests.Services.ServerSetup;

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
        var file = _dir.Combine("server", "agents-tray-server-0.10.0-linux-arm64.tar.gz");
        Directory.CreateDirectory(_dir.Combine("server"));
        File.WriteAllBytes(file, [1, 2, 3]);
        var archives = new ServerArchives(_dir.Combine("server"), "0.10.0");

        var found = archives.Find(ServerArchitecture.Arm64);

        Assert.Equal(new ServerArchive(file, "agents-tray-server-0.10.0-linux-arm64", 3), found);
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

        Assert.Equal(Path.Combine("/opt/agents-tray", "server"), ServerArchives.DefaultFolder("/opt/agents-tray"));
    }

    [Fact]
    public void The_hash_is_the_file_s_sha256()
    {
        var file = _dir.Combine("a.tar.gz");
        File.WriteAllText(file, "abc");

        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", ServerArchives.Sha256Of(file));
    }
}
