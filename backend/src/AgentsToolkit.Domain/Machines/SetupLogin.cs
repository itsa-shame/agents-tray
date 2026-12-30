using System.Text;

namespace AgentsToolkit.Domain.Machines;

/// <summary>
///     The setup login of the Add machine form (docs/remote-agents/PLAN.md, decision 10): root or a sudo user. Used for
///     one probe, kept in memory for the setup session it opens, never stored. Its <see cref="Password" /> is never
///     printed (<see cref="ToString" /> leaves it out).
/// </summary>
/// <param name="Address">A host name or an IP address.</param>
/// <param name="User">The login name.</param>
public sealed record SetupLogin(string Address, int Port, string User, SetupAuth Auth)
{
    /// <summary>The private key's full path on this computer, for <see cref="SetupAuth.KeyFile" />.</summary>
    public string? IdentityFile { get; init; }

    /// <summary>The login's password (<see cref="SetupAuth.Password" />), or the sudo password of a key login; else null.</summary>
    public string? Password { get; init; }

    /// <summary>Everything but the password, for logs and test output.</summary>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append($"Address = {Address}, Port = {Port}, User = {User}, Auth = {Auth}, ");
        builder.Append($"IdentityFile = {IdentityFile}, Password = {(Password is null ? "none" : "(hidden)")}");
        return true;
    }
}
