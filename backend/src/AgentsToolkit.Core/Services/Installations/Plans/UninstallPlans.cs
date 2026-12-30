using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Core.Services.Installations.Plans;

/// <summary>
///     How an install is removed, the way its method's documentation (or its maintainers' answers) say: a package
///     manager's
///     own command (npm, bun, Homebrew, WinGet), run in a visible terminal; for an agent's own installer, which has no
///     uninstaller, exactly its files: Claude Code's launcher and <c>~/.local/share/claude</c>; Codex's
///     <c>packages/standalone</c> and its link (on Windows the installer's <c>Programs\OpenAI\Codex</c>); the Antigravity
///     CLI's binary (on Windows its <c>%LOCALAPPDATA%\agy</c>); the old <c>~/.claude/local</c>. A distribution package and
///     an
///     install the tray does not know are left to the user. Settings, sign-ins and sessions are never touched. Every path
///     comes from the scanned install and the scan's environment, nothing else.
/// </summary>
public static class UninstallPlans
{
    /// <param name="findTool">Resolves a tool (npm, bun, brew, winget) to its full path, or null.</param>
    public static SwitchPlan For(AgentInstall install, InstallEnvironment env, Func<string, string?> findTool)
    {
        return install.Method switch
        {
            InstallMethod.Npm => SwitchPlans.WithTool(findTool, "npm", npm =>
                SwitchPlans.Run(npm, "uninstall", "--global", "--prefix",
                    SwitchPlans.NpmPrefix(install.Executable, env.Os), install.PackageId ?? "")),
            InstallMethod.Bun => SwitchPlans.WithTool(findTool, "bun",
                bun => SwitchPlans.Run(bun, "remove", "--global", install.PackageId ?? "")),
            InstallMethod.Homebrew => SwitchPlans.WithTool(findTool, "brew",
                brew => SwitchPlans.Run(brew, "uninstall", "--cask", install.PackageId ?? "")),
            InstallMethod.WinGet => SwitchPlans.WithTool(findTool, "winget", winget =>
                SwitchPlans.Run(winget, "uninstall", "--id", install.PackageId ?? "", "--exact")),
            InstallMethod.Native => new SwitchPlan.RemoveFiles([
                install.Executable, Path.Combine(env.DataHome, "claude")
            ]),
            InstallMethod.LegacyLocal => new SwitchPlan.RemoveFiles([Path.Combine(env.Home, ".claude", "local")]),
            InstallMethod.Standalone => CodexStandalone(install, env),
            InstallMethod.Script => env.Os == HostOs.Windows && env.LocalAppData is { } local
                ? new SwitchPlan.RemoveFiles([Path.Combine(local, "agy")])
                : new SwitchPlan.RemoveFiles([install.Executable]),
            InstallMethod.SystemPackage => new SwitchPlan.Unsupported(SwitchBlock.SystemPackage),
            _ => new SwitchPlan.Unsupported(SwitchBlock.UnknownInstall)
        };
    }

    /// <summary>
    ///     Whether a path may be removed: inside the user's home or <c>%LOCALAPPDATA%</c>, and neither one of them nor a
    ///     folder
    ///     holding one (<c>%LOCALAPPDATA%</c> lies inside the home on Windows). The CLI checks every path of a
    ///     <see cref="SwitchPlan.RemoveFiles" /> again before it deletes anything.
    /// </summary>
    public static bool IsRemovable(string path, InstallEnvironment env)
    {
        var comparison = env.Os == HostOs.Windows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var full = Normal(path);
        var roots = new[] { env.Home, env.LocalAppData }.OfType<string>().Select(Normal).ToList();
        return roots.Any(root => IsInside(full, root, comparison))
               && !roots.Any(root => string.Equals(root, full, comparison) || IsInside(root, full, comparison));
    }

    private static string Normal(string path)
    {
        return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }

    /// <summary><paramref name="path" /> lies below <paramref name="folder" /> (both normalised).</summary>
    private static bool IsInside(string path, string folder, StringComparison comparison)
    {
        return path.Length > folder.Length + 1 && path.StartsWith(folder, comparison)
                                               && (path[folder.Length] == Path.DirectorySeparatorChar ||
                                                   path[folder.Length] == Path.AltDirectorySeparatorChar);
    }

    /// <summary>The standalone folder, and the link or the installer's folder that runs it when that lies outside it.</summary>
    private static SwitchPlan CodexStandalone(AgentInstall install, InstallEnvironment env)
    {
        var standalone = Path.Combine(env.CodexHomeOrDefault, "packages", "standalone");
        var paths = new List<string> { standalone };
        if (env.Os == HostOs.Windows && env.LocalAppData is { } local)
        {
            var programs = Path.Combine(local, "Programs", "OpenAI", "Codex");
            if (install.Executable.StartsWith(programs, StringComparison.OrdinalIgnoreCase)) paths.Add(programs);
        }
        else if (!install.Executable.StartsWith(standalone, StringComparison.Ordinal))
        {
            paths.Add(install.Executable);
        }

        return new SwitchPlan.RemoveFiles(paths);
    }
}