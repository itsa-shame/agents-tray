namespace AgentsTray.Core.Instance.Transports;

/// <summary>The app's end of the channel.</summary>
public interface IInstanceListener : IDisposable
{
    Task<Stream> AcceptAsync(CancellationToken cancellationToken);
}
