using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Services.Launch.Models;

/// <summary>What starting a terminal came to: started, or why not (the service has logged it).</summary>
public abstract record LaunchOutcome
{
    public sealed record Started : LaunchOutcome;

    /// <summary>The folder the agent was to start in is gone.</summary>
    public sealed record FolderMissing(string Folder) : LaunchOutcome;

    /// <summary>The tray's CLI, which the terminal runs, is not where it should be.</summary>
    public sealed record CliMissing(string Path) : LaunchOutcome;

    /// <summary>The agent's executable is nowhere (Windows, Linux; on macOS the CLI looks again with a full PATH).</summary>
    public sealed record AgentNotFound(AgentKind Agent, string Command) : LaunchOutcome;

    /// <summary>No claude to run <c>setup-token</c> with.</summary>
    public sealed record ClaudeNotFound : LaunchOutcome;

    /// <summary>The terminal did not start, or the request was not one a terminal could take.</summary>
    public sealed record Failed(string Error) : LaunchOutcome;
}