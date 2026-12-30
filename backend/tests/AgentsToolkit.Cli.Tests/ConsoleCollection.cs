namespace AgentsToolkit.Cli.Tests;

/// <summary>Tests that swap <see cref="Console.In" /> run one at a time.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ConsoleCollection
{
    public const string Name = "Console";
}
