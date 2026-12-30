using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Tests.Platform;

public sealed class OpenSslTests
{
    [Fact]
    public void Windows_and_macOS_bring_their_own_cryptography()
    {
        Assert.True(OpenSsl.IsAvailable(HostOs.Windows));
        Assert.True(OpenSsl.IsAvailable(HostOs.MacOS));
    }

    [Fact]
    public void A_linux_test_machine_has_openssl()
    {
        if (!OperatingSystem.IsLinux()) return;

        Assert.True(OpenSsl.IsAvailable(HostOs.Linux));
    }
}
