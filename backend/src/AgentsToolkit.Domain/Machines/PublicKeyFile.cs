namespace AgentsToolkit.Domain.Machines;

/// <summary>
///     A public key of the user's (one of <c>~/.ssh/*.pub</c>), which setup authorizes for the service user: the tray
///     logs in with it afterwards (docs/remote-agents/PLAN.md, decision 9).
/// </summary>
/// <param name="Path">The <c>.pub</c> file's full path.</param>
/// <param name="Type"><c>ssh-ed25519</c>, <c>ssh-rsa</c>…</param>
/// <param name="Fingerprint">As ssh shows it.</param>
public sealed record PublicKeyFile(string Path, string Type, string Fingerprint)
{
    /// <summary>The key line's comment; null when it has none.</summary>
    public string? Comment { get; init; }

    /// <summary>
    ///     The private key beside it (the path without <c>.pub</c>), which the stored machine names; null when there is
    ///     none (the key is in an agent).
    /// </summary>
    public string? IdentityFile { get; init; }
}
