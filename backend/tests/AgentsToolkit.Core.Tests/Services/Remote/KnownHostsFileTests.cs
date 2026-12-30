using AgentsToolkit.Core.Services.Remote.HostKeys;
using AgentsToolkit.Core.Services.Remote.Models;

namespace AgentsToolkit.Core.Tests.Services.Remote;

public sealed class KnownHostsFileTests : IDisposable
{
    private string File => _dir.Combine("ssh", "known_hosts");

    private static readonly HostKey Ed25519 =
        new("ssh-ed25519", HostKeyLinesTests.Ed25519, HostKeyLinesTests.Ed25519Fingerprint);

    private static readonly HostKey Ecdsa =
        new("ecdsa-sha2-nistp256", HostKeyLinesTests.Ecdsa, HostKeyLinesTests.EcdsaFingerprint);

    private readonly TempDir _dir = new();

    public void Dispose()
    {
        _dir.Dispose();
    }

    [Theory]
    [InlineData("203.0.113.10", 22, "203.0.113.10")]
    [InlineData("203.0.113.10", 2222, "[203.0.113.10]:2222")]
    [InlineData("[2001:db8::10]", 22, "2001:db8::10")]
    [InlineData("2001:db8::10", 2222, "[2001:db8::10]:2222")]
    public void The_host_is_named_as_ssh_names_it(string address, int port, string expected)
    {
        Assert.Equal(expected, KnownHostsFile.HostPattern(address, port));
    }

    [Fact]
    public void A_confirmed_key_is_added_in_openssh_s_format()
    {
        KnownHostsFile.Add(File, "203.0.113.10", 2222, Ed25519);

        Assert.Equal($"[203.0.113.10]:2222 ssh-ed25519 {HostKeyLinesTests.Ed25519}\n", System.IO.File.ReadAllText(File));
        Assert.True(KnownHostsFile.Holds(File, "203.0.113.10", 2222, Ed25519));
        Assert.False(KnownHostsFile.Holds(File, "203.0.113.10", 22, Ed25519));
    }

    [Fact]
    public void A_key_confirmed_again_replaces_what_the_host_had_and_other_hosts_stay()
    {
        KnownHostsFile.Add(File, "203.0.113.10", 22, Ecdsa);
        KnownHostsFile.Add(File, "server.example", 22, Ecdsa);

        KnownHostsFile.Add(File, "203.0.113.10", 22, Ed25519);

        Assert.False(KnownHostsFile.Holds(File, "203.0.113.10", 22, Ecdsa));
        Assert.True(KnownHostsFile.Holds(File, "203.0.113.10", 22, Ed25519));
        Assert.True(KnownHostsFile.Holds(File, "server.example", 22, Ecdsa));
        Assert.Equal(2, System.IO.File.ReadAllLines(File).Length);
    }

    [Fact]
    public void Nothing_is_held_while_there_is_no_file()
    {
        Assert.False(KnownHostsFile.Holds(File, "203.0.113.10", 22, Ed25519));
    }
}
