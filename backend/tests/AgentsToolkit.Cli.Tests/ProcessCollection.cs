namespace AgentsToolkit.Cli.Tests;

/// <summary>
///     Tests that run the built CLI against a fake backend in this process run alone: run gives the backend 1 s to
///     answer, and on a busy two-core runner the other classes' blocked threads held up the fake backend's answer.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ProcessCollection
{
    public const string Name = "Process";
}
