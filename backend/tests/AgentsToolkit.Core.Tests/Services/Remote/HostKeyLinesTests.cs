using AgentsToolkit.Core.Services.Remote.HostKeys;
using AgentsToolkit.Core.Services.Remote.Models;

namespace AgentsToolkit.Core.Tests.Services.Remote;

/// <summary>Host keys in known_hosts' line format; the fingerprints are what ssh-keygen -l printed for these keys.</summary>
public sealed class HostKeyLinesTests
{
    public const string Ed25519 = "AAAAC3NzaC1lZDI1NTE5AAAAILlQyioCE85rnUodwJTBUc1v9yLDiikTinrmIhE2dCWt";
    public const string Ed25519Fingerprint = "SHA256:/DOAfOBSserLRdHechm4uAN+e4kxyOV8/6OD+UxRuwc";

    public const string Ecdsa =
        "AAAAE2VjZHNhLXNoYTItbmlzdHAyNTYAAAAIbmlzdHAyNTYAAABBBJOFaqCJ9uOvDu/KTZBgq5GjYplZbDLBVoCBm/ZJsnHgwO2jDXwUJvsvoNa4vExdt9jMDCIuQ5VfT6nGOhQhL10=";

    public const string EcdsaFingerprint = "SHA256:Sh3GbtKNRGhXQO6PiFTRw/E36DyDZOQWb+VxYtsb4VM";

    [Fact]
    public void Keyscan_lines_read_as_keys_with_ssh_s_fingerprints()
    {
        var keys = HostKeyLines.Parse(
            $"# [203.0.113.10]:2222 SSH-2.0-OpenSSH_9.2p1 Debian-2+deb12u3\n" +
            $"[203.0.113.10]:2222 ecdsa-sha2-nistp256 {Ecdsa}\r\n" +
            $"\n[203.0.113.10]:2222 ssh-ed25519 {Ed25519}\n");

        Assert.Equal(
        [
            new HostKey("ecdsa-sha2-nistp256", Ecdsa, EcdsaFingerprint),
            new HostKey("ssh-ed25519", Ed25519, Ed25519Fingerprint)
        ], keys);
    }

    [Theory]
    [InlineData("ssh-rsa", Ed25519)] // the blob names another type
    [InlineData("ssh-dss", Ed25519)] // not a type the tray takes
    [InlineData("ssh-ed25519", "AAAAC3NzaC1lZDI1NTE5")] // the type only, no key
    [InlineData("ssh-ed25519", "not base64!")]
    public void A_line_whose_blob_is_not_a_key_of_its_type_is_skipped(string type, string blob)
    {
        Assert.Null(HostKeyLines.KeyOf(type, blob));
        Assert.Empty(HostKeyLines.Parse($"server.example {type} {blob}"));
    }

    [Fact]
    public void The_preferred_key_is_ed25519_then_ecdsa_then_rsa()
    {
        var ecdsa = new HostKey("ecdsa-sha2-nistp256", Ecdsa, EcdsaFingerprint);
        var ed25519 = new HostKey("ssh-ed25519", Ed25519, Ed25519Fingerprint);

        Assert.Equal(ed25519, new HostKeyScan([ecdsa, ed25519], null).Preferred);
        Assert.Equal(ecdsa, new HostKeyScan([ecdsa], null).Preferred);
        Assert.Null(new HostKeyScan([], "no keys").Preferred);
    }
}
