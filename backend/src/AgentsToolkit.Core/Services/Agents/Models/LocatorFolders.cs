using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.Agents.Models;

/// <summary>
///     The folders an executable is looked for in, besides PATH; system-wide ones under <paramref name="SystemRoot" />
///     (<see cref="Machine.SystemRoot" />).
/// </summary>
public sealed record LocatorFolders(string Home, string? LocalAppData, string? AppData, string SystemRoot = "/")
{
    public static LocatorFolders Default()
    {
        var machine = Machine.Current;
        return new LocatorFolders(machine.Home, machine.LocalAppData, machine.AppData, machine.SystemRoot);
    }

    /// <summary>A system-wide path (<c>usr/local/bin</c>) under <see cref="SystemRoot" />.</summary>
    public string System(params string[] parts)
    {
        return Path.Combine([SystemRoot, .. parts]);
    }
}