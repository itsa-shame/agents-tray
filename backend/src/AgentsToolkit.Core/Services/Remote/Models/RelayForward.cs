using System.Globalization;

namespace AgentsToolkit.Core.Services.Remote.Models;

/// <summary>
///     A loopback port of the server that leads to a loopback port of this computer for as long as the relay's ssh
///     lives (<c>-R</c>): how a server's agents reach the shared memory's store (docs/shared-memory/PLAN.md, decision 7).
///     Both ends are loopback addresses, so nothing listens on a network interface on either side.
/// </summary>
/// <param name="RemotePort">The port the server listens on.</param>
/// <param name="LocalPort">The port on this computer the connections go to.</param>
public sealed record RelayForward(int RemotePort, int LocalPort)
{
    /// <summary>ssh's <c>-R</c> value.</summary>
    public string Spec => string.Create(CultureInfo.InvariantCulture, $"127.0.0.1:{RemotePort}:127.0.0.1:{LocalPort}");
}
