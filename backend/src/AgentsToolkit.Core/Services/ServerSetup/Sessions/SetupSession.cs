using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Services.ServerSetup.Sessions;

/// <summary>
///     A setup login after a probe that got through (docs/remote-agents/PLAN.md, R3's decisions): the login, how it
///     reaches root, the probe's facts, and the password in the askpass vault behind <see cref="Ticket" /> (the login's
///     own, or a key login's sudo password). Never stored; disposing it forgets the password.
/// </summary>
/// <param name="Id">The session's id (random, not the askpass reference).</param>
/// <param name="Login">Where and as whom.</param>
/// <param name="IdentityFile">The key file of a <see cref="SetupAuth.KeyFile" /> login.</param>
/// <param name="Ticket">The password's ticket; null when no password was given.</param>
/// <param name="Probe">What the probe found (no session or failure in it).</param>
/// <param name="Until">When the session ends at the latest.</param>
public sealed record SetupSession(
    string Id,
    SshLogin Login,
    SetupAuth Auth,
    string? IdentityFile,
    AskpassTicket? Ticket,
    MachineProbe Probe,
    DateTimeOffset Until) : IDisposable
{
    /// <summary>The names of the install the probe found, else those a new one gets.</summary>
    public ServerNames Names { get; init; } = ServerNames.Current;

    public void Dispose()
    {
        Ticket?.Dispose();
    }
}
