namespace AgentsToolkit.Transport;

/// <summary>The listening end of a local channel: one stream per connection.</summary>
public interface ILocalListener : IDisposable
{
    Task<Stream> AcceptAsync(CancellationToken cancellationToken);
}
