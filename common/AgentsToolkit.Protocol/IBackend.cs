using AgentsToolkit.Protocol.Api;

namespace AgentsToolkit.Protocol;

/// <summary>
///     The backend a client talks to: the state it publishes and one interface per area. Every call is asynchronous, as
///     a remote one will be; a failure the client should tell is a <see cref="BackendException" />. A call about what
///     belongs to a machine (a session, a subscription, an install, a launch configuration) names the machine: a
///     <c>machineId</c> parameter, or the id the value it takes carries; null is this computer, and a machine the backend
///     cannot act on is refused (<see cref="BackendErrorCode.MachineUnavailable" />), never served here instead.
/// </summary>
public interface IBackend
{
    IBackendState State { get; }

    IMachinesApi Machines { get; }

    ISessionsApi Sessions { get; }

    ISubscriptionsApi Subscriptions { get; }

    ISettingsApi Settings { get; }

    IInstallationsApi Installations { get; }

    ILaunchApi Launch { get; }

    IFoldersApi Folders { get; }

    IBrowsersApi Browsers { get; }

    IMemoryApi Memory { get; }

    IToolkitApi Toolkit { get; }
}
