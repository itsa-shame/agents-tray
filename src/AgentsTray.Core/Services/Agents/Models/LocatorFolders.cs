using AgentsTray.Core.Platform;

namespace AgentsTray.Core.Services.Agents.Models;

/// <summary>The folders an executable is looked for in, besides PATH.</summary>
public sealed record LocatorFolders(string Home, string? LocalAppData, string? AppData)
{
    public static LocatorFolders Default()
    {
        return new LocatorFolders(
            Host.HomeDirectory(),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
    }
}