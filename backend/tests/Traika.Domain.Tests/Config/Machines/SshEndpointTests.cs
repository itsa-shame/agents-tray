using Traika.Domain.Config.Machines;

namespace Traika.Domain.Tests.Config.Machines;

public class SshEndpointTests
{
    private static readonly string Key =
        OperatingSystem.IsWindows() ? @"C:\Users\user\.ssh\id_ed25519" : "/home/user/.ssh/id_ed25519";

    [Theory]
    [InlineData("server.example")]
    [InlineData("203.0.113.10")]
    [InlineData("2001:db8::10")]
    [InlineData("[2001:db8::10]")]
    [InlineData("fe80::1%eth0")]
    public void Host_names_and_addresses_pass(string address)
    {
        Assert.True(SshEndpoint.IsAddress(address));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("-oProxyCommand=x")]
    [InlineData("user@server.example")]
    [InlineData("server example")]
    [InlineData("server.example;rm")]
    public void An_address_ssh_would_read_otherwise_is_refused(string? address)
    {
        Assert.False(SshEndpoint.IsAddress(address));
    }

    [Theory]
    [InlineData("traika", true)]
    [InlineData("_svc", true)]
    [InlineData("root", true)]
    [InlineData("-root", false)]
    [InlineData("1user", false)]
    [InlineData("user name", false)]
    [InlineData("", false)]
    public void A_login_name_is_checked(string user, bool valid)
    {
        Assert.Equal(valid, SshEndpoint.IsUser(user));
    }

    [Fact]
    public void Checked_returns_the_endpoint_only_when_every_value_passes()
    {
        Assert.Equal(new SshEndpoint("203.0.113.10", 2222, "traika", Key),
            SshEndpoint.Checked("203.0.113.10", 2222, "traika", Key));
        Assert.Equal(new SshEndpoint("server.example", SshEndpoint.DefaultPort, "traika", null),
            SshEndpoint.Checked("server.example", 22, "traika", null));
        Assert.Null(SshEndpoint.Checked("server.example", 0, "traika", null));
        Assert.Null(SshEndpoint.Checked("server.example", 65536, "traika", null));
        Assert.Null(SshEndpoint.Checked("server.example", 22, "-x", null));
        Assert.Null(SshEndpoint.Checked("server.example", 22, "traika", "id_ed25519"));
    }
}
