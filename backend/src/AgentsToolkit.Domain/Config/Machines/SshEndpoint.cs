using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace AgentsToolkit.Domain.Config.Machines;

/// <summary>
///     How the tray reaches a server over SSH once it is set up: the address, the port, the user it logs in as (the
///     service user) and the identity file, never a key's content or a password (docs/remote-agents/PLAN.md, decision 9).
///     Every value ends up on an <c>ssh</c> command line or in the tray's SSH configuration, so each is checked strictly.
/// </summary>
/// <param name="Address">A host name or an IP address.</param>
/// <param name="IdentityFile">The private key's full path on this computer; null = the SSH agent or the user's SSH configuration.</param>
public sealed partial record SshEndpoint(string Address, int Port, string User, string? IdentityFile)
{
    public const int DefaultPort = 22;

    public const int MaxAddressLength = 253;

    private const int MaxPort = 65535;

    /// <summary>The endpoint when every value passes its check; else null (a stored row that does not read).</summary>
    public static SshEndpoint? Checked(string? address, int port, string? user, string? identityFile)
    {
        if (!IsAddress(address) || !IsPort(port) || !IsUser(user)) return null;

        if (identityFile is not null && ValueChecks.FullPath(identityFile) is null) return null;

        return new SshEndpoint(address, port, user, identityFile);
    }

    /// <summary>
    ///     A host name, an IPv4 address or an IPv6 one (with a zone): letters, digits and <c>. - _ : % [ ]</c>, not starting
    ///     with a dash (ssh would read an option).
    /// </summary>
    public static bool IsAddress([NotNullWhen(true)] string? address)
    {
        return address is { Length: > 0 and <= MaxAddressLength } && address[0] != '-' &&
               AddressPattern().IsMatch(address);
    }

    public static bool IsPort(int port)
    {
        return port is >= 1 and <= MaxPort;
    }

    /// <summary>A login name as Debian and Ubuntu allow it: a letter or an underscore first, at most 32.</summary>
    public static bool IsUser([NotNullWhen(true)] string? user)
    {
        return user is not null && UserPattern().IsMatch(user);
    }

    [GeneratedRegex(@"\A[A-Za-z0-9._:%\[\]-]+\z")]
    private static partial Regex AddressPattern();

    [GeneratedRegex(@"\A[A-Za-z_][A-Za-z0-9._-]{0,31}\z")]
    private static partial Regex UserPattern();
}
