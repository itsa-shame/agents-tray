using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Core.Services.Remote.Models;

/// <summary>
///     A login that is not a stored machine's: the setup login of the Add machine form (root or a sudo user), used while
///     a server is set up, never stored (docs/remote-agents/PLAN.md, decision 10). Each value is checked as a stored
///     endpoint's is, since it ends up on an <c>ssh</c> command line.
/// </summary>
public sealed record SshLogin
{
    public string Address { get; }

    public int Port { get; }

    public string User { get; }

    /// <exception cref="ArgumentException">A value <c>ssh</c> would not read as one (<see cref="SshEndpoint" />'s checks).</exception>
    public SshLogin(string address, int port, string user)
    {
        if (!SshEndpoint.IsAddress(address)) throw new ArgumentException($"Not a host name or address: {address}", nameof(address));
        if (!SshEndpoint.IsPort(port)) throw new ArgumentException($"Not a port: {port}", nameof(port));
        if (!SshEndpoint.IsUser(user)) throw new ArgumentException($"Not a login name: {user}", nameof(user));

        Address = address;
        Port = port;
        User = user;
    }
}
