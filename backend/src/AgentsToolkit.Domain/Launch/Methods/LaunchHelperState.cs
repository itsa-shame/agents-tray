namespace AgentsToolkit.Domain.Launch.Methods;

/// <summary>Whether an IDE has the tray's helper (the VS Code extension, the JetBrains plugin) a launch in it needs.</summary>
public enum LaunchHelperState
{
    /// <summary>A terminal: no helper.</summary>
    NotNeeded,

    /// <summary>Not installed: a launch in the IDE would open the folder and nothing else.</summary>
    Missing,

    /// <summary>Installed, older than the one the tray carries.</summary>
    Outdated,

    /// <summary>The tray's version is installed (a JetBrains IDE loads it after its next start).</summary>
    Installed
}
