using AgentsTray.Core.Platform;

namespace AgentsTray.Core.Services.Agents.Models;

/// <summary>The folders an executable is looked for in, besides PATH.</summary>
public sealed record LocatorFolders(string Home, string? LocalAppData, string? AppData)
{
    public static LocatorFolders Default()
    {
        var machine = Machine.Current;
        return new LocatorFolders(machine.Home, machine.LocalAppData, machine.AppData);
    }
}