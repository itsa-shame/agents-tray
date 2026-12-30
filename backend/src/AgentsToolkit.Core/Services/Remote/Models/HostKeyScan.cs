namespace AgentsToolkit.Core.Services.Remote.Models;

/// <summary>
///     What a server presented as its host keys: the keys, the one to show for confirmation (<see cref="Preferred" />:
///     the strongest type, which ssh negotiates once it knows that key), and why there are none when there are none.
/// </summary>
/// <param name="Problem">Why no key came (unreachable, no ssh); null when keys came.</param>
public sealed record HostKeyScan(IReadOnlyList<HostKey> Keys, string? Problem)
{
    /// <summary>The key to confirm and trust; null when none came.</summary>
    public HostKey? Preferred => Keys.OrderBy(key => Rank(key.Type)).FirstOrDefault();

    /// <summary>Why no key came, as a kind (no ssh, unreachable…); null when keys came.</summary>
    public SshFailureKind? ProblemKind { get; init; }

    /// <summary>The key types in the order the tray prefers them.</summary>
    private static readonly string[] PreferredTypes =
        ["ssh-ed25519", "ecdsa-sha2-nistp256", "ecdsa-sha2-nistp384", "ecdsa-sha2-nistp521", "ssh-rsa"];

    private static int Rank(string type)
    {
        var rank = Array.IndexOf(PreferredTypes, type);
        return rank >= 0 ? rank : PreferredTypes.Length;
    }
}
