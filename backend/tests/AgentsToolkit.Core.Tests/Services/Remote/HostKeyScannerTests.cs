using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Remote.HostKeys;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Tests.Services.Remote;

/// <summary>The host key read through ssh's own key exchange into a throwaway known-hosts file.</summary>
public sealed class HostKeyScannerTests : IDisposable
{
    private readonly TempDir _dir = new();

    private string Scratch => _dir.Combine("ssh");

    public void Dispose()
    {
        _dir.Dispose();
    }

    [Fact]
    public void The_key_ssh_added_to_its_throwaway_file_is_the_scan_and_the_file_goes()
    {
        var runner = new FakeRunner((spec, _) =>
        {
            File.WriteAllText(KnownHostsOf(spec), $"[203.0.113.10]:2222 ssh-ed25519 {HostKeyLinesTests.Ed25519}\n");
            return new CommandResult(255, "", "agents-toolkit@203.0.113.10: Permission denied ().");
        });

        var scan = new HostKeyScanner(runner, () => "/usr/bin/ssh", Scratch, Host.Current).Scan("203.0.113.10", 2222);

        Assert.Null(scan.Problem);
        Assert.Equal(HostKeyLinesTests.Ed25519Fingerprint, scan.Preferred?.Fingerprint);
        Assert.Empty(Directory.GetFiles(Scratch));
    }

    [Fact]
    public void The_probe_reads_no_configuration_trusts_nothing_and_offers_no_login()
    {
        var spec = new HostKeyScanner(new FakeRunner((_, _) => FakeRunner.Ok()), () => "ssh", Scratch, HostOs.Linux)
            .Command("/usr/bin/ssh", "[2001:db8::10]", 22, "/home/user/.local/share/AgentsToolkit/ssh/scan.known_hosts");

        Assert.Equal(
        [
            "-F", "none", "-T", "-p", "22", "-l", "agents-toolkit",
            "-o", "BatchMode=yes",
            "-o", "UserKnownHostsFile=/home/user/.local/share/AgentsToolkit/ssh/scan.known_hosts",
            "-o", "GlobalKnownHostsFile=none",
            "-o", "StrictHostKeyChecking=accept-new",
            "-o", "PubkeyAuthentication=no",
            "-o", "PasswordAuthentication=no",
            "-o", "KbdInteractiveAuthentication=no",
            "-o", "GSSAPIAuthentication=no",
            "-o", "HostbasedAuthentication=no",
            "-o", "ConnectTimeout=10",
            "-o", "LogLevel=ERROR",
            "2001:db8::10", "--", "true"
        ], spec.Arguments);
    }

    [Fact]
    public void No_key_comes_with_ssh_s_own_words_or_a_sentence_and_a_missing_ssh_is_said_so()
    {
        var refused = new HostKeyScanner(new FakeRunner((_, _) =>
                new CommandResult(255, "", "ssh: connect to host 203.0.113.10 port 22: Connection refused\r\n")),
            () => "ssh", Scratch, Host.Current);
        var silent = new HostKeyScanner(new FakeRunner((_, _) => FakeRunner.Ok()), () => "ssh", Scratch, Host.Current);
        var missing = new HostKeyScanner(new FakeRunner((_, _) => FakeRunner.Ok()), () => null, Scratch, Host.Current);

        Assert.Equal("ssh: connect to host 203.0.113.10 port 22: Connection refused",
            refused.Scan("203.0.113.10", 22).Problem);
        Assert.Equal("The server at server.example port 22 presented no host key.",
            silent.Scan("server.example", 22).Problem);
        Assert.Equal("No ssh was found on this computer (OpenSSH's client).", missing.Scan("server.example", 22).Problem);
    }

    [Fact]
    public void An_address_ssh_would_read_as_an_option_is_refused()
    {
        var scanner = new HostKeyScanner(new FakeRunner((_, _) => FakeRunner.Ok()), () => "ssh", Scratch, Host.Current);

        Assert.Throws<ArgumentException>(() => scanner.Scan("-oProxyCommand=x", 22));
        Assert.Throws<ArgumentException>(() => scanner.Scan("server.example", 70000));
    }

    /// <summary>The throwaway known-hosts file the probe names in its options.</summary>
    private static string KnownHostsOf(ProcessStartSpec spec)
    {
        const string option = "UserKnownHostsFile=";
        return spec.Arguments.Single(argument => argument.StartsWith(option, StringComparison.Ordinal))[option.Length..];
    }
}
