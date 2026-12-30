using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Protocol;

namespace AgentsToolkit.Backend.Machines;

/// <summary>
///     Why a server's backend could not be reached, as the inner exception of the
///     <see cref="BackendErrorCode.MachineUnavailable" /> failure the connection reports (the API's failures stay
///     <see cref="BackendException" />s; the problem is for the machine's state).
/// </summary>
public sealed class ServerConnectException(ServerProblem problem, string message, string? build = null)
    : Exception(message)
{
    public ServerProblem Problem { get; } = problem;

    /// <summary>The server part's build when it is not this tray's (<see cref="ServerProblem.OtherBuild" />).</summary>
    public string? Build { get; } = build;

    /// <summary>The problem behind a failed call or connection; null when it was not a connection's.</summary>
    public static ServerProblem? Of(Exception error)
    {
        return Inside(error)?.Problem;
    }

    /// <summary>The connection's failure itself, or the one inside a call's failure; null when it was not a connection's.</summary>
    public static ServerConnectException? Inside(Exception error)
    {
        return error as ServerConnectException ?? error.InnerException as ServerConnectException;
    }

    /// <summary>The failure as the API reports it, this as its inner exception.</summary>
    public BackendException AsBackendException()
    {
        return new BackendException(BackendErrorCode.MachineUnavailable, Message, this);
    }
}
