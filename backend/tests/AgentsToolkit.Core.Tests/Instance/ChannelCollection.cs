namespace AgentsToolkit.Core.Tests.Instance;

/// <summary>
///     Tests on the real instance channel run alone. Its listener makes the next free pipe instance on the thread pool
///     after a client connects; on a busy two-core runner the other classes' blocked threads held that up past a
///     second, and a second client found no free instance.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ChannelCollection
{
    public const string Name = "Channel";
}
