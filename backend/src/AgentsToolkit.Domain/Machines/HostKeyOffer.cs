namespace AgentsToolkit.Domain.Machines;

/// <summary>
///     A server's host key as it presents it now, for the user to confirm before the first login (docs/remote-agents/
///     PLAN.md, Setting a machine up, step 2).
/// </summary>
/// <param name="Trusted">Whether the tray's or the user's known hosts already trust this key for this address and port.</param>
public sealed record HostKeyOffer(string Address, int Port, bool Trusted)
{
    /// <summary><c>ssh-ed25519</c>, <c>ecdsa-sha2-nistp256</c>…; null when no key came.</summary>
    public string? KeyType { get; init; }

    /// <summary>As ssh shows it: <c>SHA256:</c> and the blob's SHA-256 in base64 without padding; null when no key came.</summary>
    public string? Fingerprint { get; init; }

    /// <summary>Why no key came (no ssh, unreachable); null when one came.</summary>
    public SetupFailure? Failure { get; init; }
}
