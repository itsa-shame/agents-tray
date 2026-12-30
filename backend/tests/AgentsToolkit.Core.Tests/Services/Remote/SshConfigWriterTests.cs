using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Remote.Config;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Domain.Config.Machines;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Core.Tests.Services.Remote;

public sealed class SshConfigWriterTests : IDisposable
{
    private static readonly ServerMachine Build = ServerMachine.Server("build", "Build",
        new SshEndpoint("203.0.113.10", 22, "agents-toolkit", null));

    private static readonly ServerMachine Lab = ServerMachine.Server("lab", "Lab",
        new SshEndpoint("203.0.113.11", 22, "agents-toolkit", null));

    private readonly TempDir _dir = new();
    private readonly AppPaths _paths;
    private readonly SshUserFiles _user;

    public SshConfigWriterTests()
    {
        _paths = new AppPaths(_dir.Combine("data"));
        _user = new SshUserFiles(_dir.Write("home/.ssh/config", "Host *\n    ServerAliveInterval 60\n"),
            _dir.Combine("home", ".ssh", "known_hosts"));
    }

    public void Dispose()
    {
        _dir.Dispose();
    }

    [Fact]
    public void The_file_is_written_once_and_again_only_when_the_servers_change()
    {
        var writer = new SshConfigWriter(_paths, _user, Host.Current);

        Assert.True(writer.Write([Build]));
        Assert.False(writer.Write([Build]));
        Assert.True(writer.Write([Build, Lab]));

        var text = File.ReadAllText(_paths.SshConfigFile);
        Assert.Contains("Host agents-tray-build", text);
        Assert.Contains("Host agents-tray-lab", text);
    }

    [Fact]
    public void A_new_writer_leaves_a_file_that_already_holds_the_text_and_one_that_went_is_written_again()
    {
        new SshConfigWriter(_paths, _user, Host.Current).Write([Build]);
        var writer = new SshConfigWriter(_paths, _user, Host.Current);

        Assert.False(writer.Write([Build]));
        File.Delete(_paths.SshConfigFile);
        Assert.True(writer.Write([Build]));
        Assert.True(File.Exists(_paths.SshConfigFile));
    }

    [Fact]
    public void The_user_s_own_files_are_never_written()
    {
        var before = File.ReadAllText(_user.Config);

        new SshConfigWriter(_paths, _user, Host.Current).Write([Build]);

        Assert.Equal(before, File.ReadAllText(_user.Config));
        Assert.False(File.Exists(_user.KnownHosts));
        Assert.Equal([_paths.SshConfigFile], Directory.GetFiles(_paths.SshDir));
    }

    [Fact]
    public void On_macOS_and_Linux_the_file_is_its_owner_s_alone()
    {
        if (OperatingSystem.IsWindows()) return;

        new SshConfigWriter(_paths, _user, Host.Current).Write([Build]);

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(_paths.SshConfigFile));
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
            File.GetUnixFileMode(_paths.SshDir));
    }
}
