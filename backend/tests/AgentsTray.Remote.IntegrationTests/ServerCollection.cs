namespace AgentsTray.Remote.IntegrationTests;

/// <summary>
///     The tests against containers share one published server part (publishing it twice at once would collide in the
///     projects' obj folders) and run one after another (each builds an image and runs sshd).
/// </summary>
[CollectionDefinition(Name)]
public sealed class ServerCollection : ICollectionFixture<ServerPackage>
{
    public const string Name = "server part";
}
