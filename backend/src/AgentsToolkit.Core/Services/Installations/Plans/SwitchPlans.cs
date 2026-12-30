using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Processes;
using AgentsToolkit.Domain.Versions;

namespace AgentsToolkit.Core.Services.Installations.Plans;

/// <summary>
///     The command each install method takes to move to a given version, the documented one where there is one:
///     <c>claude install &lt;version&gt;</c>, Codex's installer with <c>--release</c> / <c>CODEX_RELEASE</c>,
///     <c>npm install --global --prefix &lt;the install's prefix&gt; &lt;package&gt;@&lt;version&gt;</c>,
///     <c>bun add --global</c>,
///     <c>winget install --id … --version … --force</c>. The version is checked first: it is the only value from outside
///     that reaches a command line.
/// </summary>
public static class SwitchPlans
{
    /// <param name="findTool">Resolves a tool (npm, bun, winget) to its full path on PATH, or null.</param>
    public static SwitchPlan For(AgentInstall install, string version, HostOs os, Func<string, string?> findTool)
    {
        var target = SemanticVersion.Parse(version)?.ToString() ??
                     throw new ArgumentException($"Not a version: {version}", nameof(version));
        return install.Method switch
        {
            InstallMethod.Native => Run(install.Executable, "install", target),
            InstallMethod.Npm => WithTool(findTool, "npm", npm => Run(npm, "install", "--global", "--prefix",
                NpmPrefix(install.Executable, os),
                $"{install.PackageId}@{target}")),
            InstallMethod.LegacyLocal => WithTool(findTool, "npm", npm => Run(npm, "install", "--prefix",
                Parent(install.Executable, os), $"{install.PackageId}@{target}")),
            InstallMethod.Bun => WithTool(findTool, "bun",
                bun => Run(bun, "add", "--global", $"{install.PackageId}@{target}")),
            InstallMethod.WinGet => WithTool(findTool, "winget", winget => Run(winget, "install", "--id",
                install.PackageId ?? "", "--exact", "--version", target,
                "--force")),
            InstallMethod.Standalone => os == HostOs.Windows
                ? Run("powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command",
                    $"$env:CODEX_RELEASE='{target}'; irm {Machine.Current.Url(CodexInstallation.InstallPs1)} | iex")
                : Run("/bin/sh", "-c",
                    $"curl -fsSL {Machine.Current.Url(CodexInstallation.InstallSh)} | sh -s -- --release {target}"),
            InstallMethod.Script => new SwitchPlan.ReplaceAgy(install.Executable),
            InstallMethod.Homebrew => new SwitchPlan.Unsupported(SwitchBlock.HomebrewKeepsNewest),
            InstallMethod.SystemPackage => new SwitchPlan.Unsupported(SwitchBlock.SystemPackage),
            _ => new SwitchPlan.Unsupported(SwitchBlock.UnknownInstall)
        };
    }

    /// <summary>The prefix an npm install lives in: the shim's folder (Windows), else the folder above its <c>bin</c>.</summary>
    public static string NpmPrefix(string executable, HostOs os)
    {
        var bin = Parent(executable, os);
        return os == HostOs.Windows ? bin : Parent(bin, os);
    }

    /// <summary>The folder above a path in the target OS's own separators (the app may plan for another OS in tests).</summary>
    private static string Parent(string path, HostOs os)
    {
        char[] separators = os == HostOs.Windows ? ['\\', '/'] : ['/'];
        var trimmed = path.TrimEnd(separators);
        var at = trimmed.LastIndexOfAny(separators);
        return at > 0 ? trimmed[..at] : path;
    }

    internal static SwitchPlan WithTool(Func<string, string?> findTool, string tool, Func<string, SwitchPlan> plan)
    {
        return findTool(tool) is { } path ? plan(path) : new SwitchPlan.Unsupported(SwitchBlock.ToolMissing, tool);
    }

    internal static SwitchPlan.Run Run(string fileName, params string[] arguments)
    {
        return new SwitchPlan.Run(new ProcessStartSpec(fileName, arguments, ProcessStartSpec.NoEnvironment, null));
    }
}