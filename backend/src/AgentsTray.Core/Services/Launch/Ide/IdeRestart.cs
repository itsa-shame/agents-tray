using AgentsTray.Domain.Launch.Methods;

namespace AgentsTray.Core.Services.Launch.Ide;

/// <summary>A launch in an IDE whose just installed helper waits for the IDE's restart (a JetBrains IDE).</summary>
public static class IdeRestart
{
    /// <summary>The IDE's name when a launch in it waits for its restart; null otherwise.</summary>
    public static string? NameIfAwaited(LaunchApp app, IIdeHelpers ide)
    {
        return app.Kind == LaunchAppKind.JetBrains && ide.AwaitsRestart(app.Id) ? app.Name : null;
    }
}
