namespace AgentsToolkit.Core.Services.Launch.Run;

/// <summary>What a headless process left: its exit code, its output and the end of its error output.</summary>
public sealed record HeadlessOutput(int ExitCode, string Output, string ErrorTail);
