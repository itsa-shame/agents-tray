using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Launch;

/// <summary>What starting a terminal came to: started, or why not (the service has logged it).</summary>
public abstract record LaunchOutcome
{
    /// <summary>
    ///     The terminal or the IDE took the launch; <paramref name="LaunchId" /> names it in <c>launch.settled</c>, which
    ///     tells when its agent opened (null for the terminals that are not an agent's: a sign-in, an install).
    /// </summary>
    public sealed record Started(string? LaunchId = null) : LaunchOutcome;

    /// <summary>The folder the agent was to start in is gone.</summary>
    public sealed record FolderMissing(string Folder) : LaunchOutcome;

    /// <summary>The tray's CLI, which the terminal runs, is not where it should be.</summary>
    public sealed record CliMissing(string Path) : LaunchOutcome;

    /// <summary>The agent's executable is nowhere (Windows, Linux; on macOS the CLI looks again with a full PATH).</summary>
    public sealed record AgentNotFound(AgentKind Agent, string Command) : LaunchOutcome;

    /// <summary>The launch method (a terminal or an IDE) is not on this machine any more.</summary>
    public sealed record AppMissing(string AppId) : LaunchOutcome;

    /// <summary>The IDE lacks the tray's helper (Settings › Launch › Method installs it).</summary>
    public sealed record HelperMissing(string AppId, string Name) : LaunchOutcome;

    /// <summary>The terminal did not start, or the request was not one a terminal could take.</summary>
    public sealed record Failed(string Error) : LaunchOutcome;

    /// <summary>
    ///     A launch on a server in a folder that has no copy there yet: nothing was started. The client confirms the
    ///     review (<c>folders.map</c> with answers) and launches again (docs/remote-agents/PLAN.md, Launching).
    /// </summary>
    public sealed record FolderNotMapped(Folders.FolderReview Review) : LaunchOutcome;

    /// <summary>
    ///     A launch on a server without the user's word on what the server may have of this computer's: nothing was started.
    ///     The client asks and launches again with the answer (<see cref="LaunchRequest.Access" />).
    /// </summary>
    public sealed record AccessNotGiven(Machines.ServerAccessOffer Offer) : LaunchOutcome;
}