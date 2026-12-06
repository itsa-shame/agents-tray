using AgentsTray.Protocol.Api;

namespace AgentsTray.Protocol;

/// <summary>
///     The backend a client talks to: the state it publishes and one interface per area. Every call is asynchronous, as
///     a remote one will be; a failure the client should tell is a <see cref="BackendException" />.
/// </summary>
public interface IBackend
{
    IBackendState State { get; }

    ISessionsApi Sessions { get; }

    ISubscriptionsApi Subscriptions { get; }

    ISettingsApi Settings { get; }

    IInstallationsApi Installations { get; }

    ILaunchApi Launch { get; }
}
