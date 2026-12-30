namespace AgentsToolkit.Cli.Tests;

/// <summary>How a run of the built CLI ended: its exit code and what it printed.</summary>
internal sealed record CliResult(int Code, string Output, string Error);
