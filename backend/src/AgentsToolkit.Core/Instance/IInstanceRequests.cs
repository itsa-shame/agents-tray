namespace AgentsToolkit.Core.Instance;

/// <summary>What the running app does with the requests on its instance channel; called on thread-pool threads.</summary>
public interface IInstanceRequests
{
    /// <summary>A later start's --show (open the card) or --exit (the installers use it).</summary>
    void Deliver(InstanceMessage message);
}
