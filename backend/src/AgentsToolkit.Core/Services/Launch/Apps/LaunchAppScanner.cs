using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Apps.Models;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Core.Services.Launch.Apps;

/// <summary>
///     The launch methods this machine has: the terminals (<see cref="TerminalApps" />), the VS Code builds and the
///     JetBrains IDEs, each IDE with the state of the tray's helper in it. Only files are read: no program is started.
/// </summary>
/// <param name="linuxTerminal">Linux: the terminal Launch › Terminal resolves to now (typed, else automatic).</param>
public sealed class LaunchAppScanner(HostOs os, Machine machine, Func<string> linuxTerminal)
{
    public IReadOnlyList<FoundApp> Scan()
    {
        var path = Environment.GetEnvironmentVariable("PATH");
        string? OnPath(string program)
        {
            return Executables.OnPath(os, program, path);
        }

        var icons = os == HostOs.Linux ? DesktopEntries.Icons(machine) : new Dictionary<string, string>();
        var terminals = TerminalApps.Find(os, machine, OnPath, os == HostOs.Linux ? linuxTerminal() : "", icons);
        var vsCode = VsCodeBuilds.Find(os, machine, OnPath)
            .Select(found => found with
            {
                App = found.App with
                {
                    Helper = IdeHelpers.VsCodeState(found.HelperFolder!),
                    Icon = found.App.Icon ?? icons.GetValueOrDefault(Path.GetFileName(found.App.Path))
                }
            });
        var jetBrains = JetBrainsInstalls.Find(os, JetBrainsInstalls.CandidateHomes(os, machine))
            .Select(install =>
            {
                var plugins = JetBrainsInstalls.PluginsFolder(os, machine, install.DataDirectoryName);
                return new FoundApp(
                    new LaunchApp(install.Id, LaunchAppKind.JetBrains, install.Name,
                        os == HostOs.MacOS ? install.Home : install.Launcher,
                        install.Icon ?? (os == HostOs.MacOS ? install.Home : install.Launcher), install.Version,
                        IdeHelpers.JetBrainsState(plugins)),
                    plugins, install.Launcher);
            });
        var neovim = NeovimInstalls.Find(os, machine, OnPath, icons) is { } found ? [found] : Array.Empty<FoundApp>();
        return terminals.Concat(vsCode).Concat(jetBrains).Concat(neovim).DistinctBy(found => found.App.Id).ToList();
    }

    /// <summary>What clients see of <see cref="Scan" />.</summary>
    public LaunchAppsSnapshot Snapshot()
    {
        return Snapshot(Scan());
    }

    public LaunchAppsSnapshot Snapshot(IReadOnlyList<FoundApp> found)
    {
        return new LaunchAppsSnapshot(found.Select(app => app.App).ToList(), TerminalApps.SystemId(os));
    }
}
