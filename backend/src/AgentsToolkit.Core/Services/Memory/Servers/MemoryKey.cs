namespace AgentsToolkit.Core.Services.Memory.Servers;

/// <summary>
///     A machine's own key to the store, as the store answers once when it issues it: the credential's id (kept here,
///     to revoke it) and the secret (sent to the machine, never kept or logged here).
/// </summary>
public sealed class MemoryKey(string credentialId, string token)
{
    public string CredentialId => credentialId;

    public string Token => token;

    /// <summary>Never the secret.</summary>
    public override string ToString()
    {
        return $"key {credentialId}";
    }
}
