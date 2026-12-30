namespace AgentsToolkit.Core.Services.Remote.Models;

/// <summary>
///     A server's public host key as <c>known_hosts</c> keeps it: its type and the key
///     blob in base64 (checked to be an SSH key of that type when read).
/// </summary>
/// <param name="Type"><c>ssh-ed25519</c>, <c>ecdsa-sha2-nistp256</c>, <c>ssh-rsa</c>…</param>
/// <param name="Base64">The key blob, base64 as in an OpenSSH public key.</param>
/// <param name="Fingerprint">What ssh shows for it: <c>SHA256:</c> and the blob's SHA-256 in base64 without padding.</param>
public sealed record HostKey(string Type, string Base64, string Fingerprint);
