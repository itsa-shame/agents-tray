using AgentsTray.Domain.Launch;

namespace AgentsTray.Core.Instance;

public enum InstanceMessage
{
    Show,
    Exit
}

/// <summary>What the running app does with the requests on its instance channel; called on thread-pool threads.</summary>
public interface IInstanceRequests
{
    /// <summary>A later start's --show (open the card) or --exit (the installers use it).</summary>
    void Deliver(InstanceMessage message);

    /// <summary>
    ///     The settings of a launch, from the state in use; null while the app cannot answer yet (it is starting), and the
    ///     CLI then reads the database. Never throws.
    /// </summary>
    LaunchSettings? Answer(LaunchQuery query);
}
