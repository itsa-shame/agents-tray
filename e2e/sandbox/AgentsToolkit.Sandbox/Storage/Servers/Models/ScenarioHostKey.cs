namespace AgentsToolkit.Sandbox.Storage.Servers.Models;

/// <summary>The server's host key: an SSH public key's type and base64 blob.</summary>
public sealed record ScenarioHostKey(string Type, string Base64)
{
    /// <summary>A made-up ed25519 key (32 bytes of 0x11), the same for every server unless a test sets another.</summary>
    public static ScenarioHostKey Default { get; } = new("ssh-ed25519",
        "AAAAC3NzaC1lZDI1NTE5AAAAIBERERERERERERERERERERERERERERERERERERERERER");
}
