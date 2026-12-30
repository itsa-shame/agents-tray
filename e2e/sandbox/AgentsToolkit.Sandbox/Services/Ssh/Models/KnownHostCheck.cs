namespace AgentsToolkit.Sandbox.Services.Ssh.Models;

/// <summary>What the known_hosts files say of a server's key: trusted, not there, or another key of that type is.</summary>
public enum KnownHostCheck
{
    Known,
    Unknown,
    Changed
}
