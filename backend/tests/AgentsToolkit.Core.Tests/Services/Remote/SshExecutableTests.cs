using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Remote.Ssh;

namespace AgentsToolkit.Core.Tests.Services.Remote;

public sealed class SshExecutableTests
{
    [Fact]
    public void Windows_takes_its_own_openssh_before_any_on_path()
    {
        var found = SshExecutable.Find(SshExecutable.Ssh, HostOs.Windows, @"C:\Windows",
            @"C:\Program Files\Git\usr\bin;C:\Windows\System32", _ => true);

        Assert.Equal(@"C:\Windows\System32\OpenSSH\ssh.exe", found);
    }

    [Fact]
    public void Without_windows_own_openssh_the_first_on_path_is_taken()
    {
        var found = SshExecutable.Find("ssh-keygen", HostOs.Windows, @"C:\Windows",
            @"relative\bin;C:\Tools\OpenSSH\;D:\Other", path => path.StartsWith(@"C:\Tools", StringComparison.Ordinal));

        Assert.Equal(@"C:\Tools\OpenSSH\ssh-keygen.exe", found);
    }

    [Fact]
    public void Linux_and_macOS_take_usr_bin_first()
    {
        Assert.Equal("/usr/bin/ssh", SshExecutable.Find(SshExecutable.Ssh, HostOs.Linux, null, "/opt/bin:/usr/bin", _ => true));
        Assert.Equal("/opt/homebrew/bin/ssh",
            SshExecutable.Find(SshExecutable.Ssh, HostOs.MacOS, null, "/opt/homebrew/bin:/usr/local/bin",
                path => path.StartsWith("/opt", StringComparison.Ordinal)));
    }

    [Fact]
    public void None_anywhere_is_null()
    {
        Assert.Null(SshExecutable.Find(SshExecutable.Ssh, HostOs.Linux, null, "/usr/local/bin:/bin", _ => false));
        Assert.Null(SshExecutable.Find(SshExecutable.Ssh, HostOs.Windows, null, null, _ => false));
    }
}
