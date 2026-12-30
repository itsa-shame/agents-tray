using AgentsToolkit.Core.Services.Remote;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.ServerSetup.Failures;
using AgentsToolkit.Core.Services.ServerSetup.Sessions;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Processes;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Core.Services.ServerSetup.Flows;

/// <summary>
///     Who a step's ssh logs in as: the setup login of a session (by its password through askpass, its key file, or the
///     user's SSH configuration), the service user before its machine is stored (with the chosen key), or a stored
///     server (through the tray's configuration). <see cref="Password" /> is the line a root step's wrapper feeds to
///     sudo: the session's password, or none.
/// </summary>
/// <param name="Spec">The ssh command line for a remote command.</param>
/// <param name="Password">The sudo password now (null for none).</param>
/// <param name="Label">What the log calls the server.</param>
public sealed record SetupTarget(Func<RemoteCommand, ProcessStartSpec> Spec, Func<string?> Password, string Label)
{
    /// <summary>The setup login a probe opened.</summary>
    /// <exception cref="SetupFailedException">At its use: the password has gone (the session expired).</exception>
    public static SetupTarget OfSession(IRemoteService remote, SetupSession session)
    {
        return new SetupTarget(command => session.Auth == SetupAuth.Password && session.Ticket is { } ticket
                ? remote.PasswordCommand(session.Login, command, ticket)
                : remote.KeyCommand(session.Login, session.IdentityFile, command),
            () => session.Ticket is null
                ? null
                : remote.Askpass.Answer(session.Ticket.Reference) ??
                  throw SetupFailedException.Of(SetupFailureReason.SessionExpired, null, session.Id),
            $"{session.Login.User}@{session.Login.Address}");
    }

    /// <summary>The service user of a server being set up, before its machine is stored.</summary>
    /// <param name="endpoint">With the private key of the authorized public key; no key when an agent holds it.</param>
    public static SetupTarget OfServiceUser(IRemoteService remote, SshEndpoint endpoint)
    {
        var login = new SshLogin(endpoint.Address, endpoint.Port, endpoint.User);
        return new SetupTarget(command => remote.KeyCommand(login, endpoint.IdentityFile, command), () => null,
            $"{endpoint.User}@{endpoint.Address}");
    }

    /// <summary>A stored server's service user, through the tray's configuration.</summary>
    public static SetupTarget OfMachine(IRemoteService remote, ServerMachine server)
    {
        return new SetupTarget(command => remote.ServerCommand(server, command), () => null, server.Id);
    }
}
