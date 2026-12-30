namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     The tests against a real server share that one machine, so they run one after another. The tests against
///     containers are each a collection of their own (a class fixture of <see cref="ServerPackage" />): their classes
///     run side by side, as many at once as xunit.runner.json allows, each case on a container of its own.
/// </summary>
[CollectionDefinition(Name)]
public sealed class ServerCollection : ICollectionFixture<ServerPackage>
{
    public const string Name = "real server";
}
