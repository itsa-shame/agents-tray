namespace AgentsToolkit.Domain.Launch.Methods;

/// <summary>What installing the tray's helper into an IDE came to (<c>launch.installHelper</c>).</summary>
/// <param name="State">The helper's state in the IDE afterwards.</param>
/// <param name="RestartNeeded">The IDE loads it only after its next start (a JetBrains IDE).</param>
/// <param name="Error">Why it failed; null when it was installed.</param>
public sealed record HelperInstallOutcome(LaunchHelperState State, bool RestartNeeded, string? Error)
{
    public bool Succeeded => Error is null;
}
