namespace AgentsTray.Sandbox.Tests;

/// <summary>Tests that swap Console.Out run one after another: the console is process-wide.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ConsoleCollection
{
    public const string Name = "Console";
}
