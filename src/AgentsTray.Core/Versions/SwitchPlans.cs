using AgentsTray.Core.Launch;
using AgentsTray.Core.Platform;
using AgentsTray.Domain.Versions;

namespace AgentsTray.Core.Versions;

/// <summary>Why an install cannot be moved to another version from the app.</summary>
public enum SwitchBlock
{
    /// <summary>Homebrew keeps only a cask's newest version.</summary>
    HomebrewKeepsNewest,

    /// <summary>apt / dnf / apk: the distribution's package manager picks versions, with administrator rights.</summary>
    SystemPackage,

    /// <summary>A binary the app does not know how it got there.</summary>
    UnknownInstall,

    /// <summary>The tool the method needs (npm, bun, winget) is not on PATH.</summary>
    ToolMissing
}

/// <summary>How an install moves to another version.</summary>
public abstract record SwitchPlan
{
    /// <summary>The method's own command (run in a terminal, so its questions and progress show).</summary>
    public sealed record Run(ProcessStartSpec Spec) : SwitchPlan
    {
        /// <summary>The command as a shell would show it.</summary>
        public string Display => string.Join(' ', new[] { Spec.FileName }.Concat(Spec.Arguments).Select(Quote));

        private static string Quote(string part)
        {
            return part.Length > 0 && part.All(c => char.IsLetterOrDigit(c) || "-_./:\\@=".Contains(c))
                ? part
                : ShellQuote.Posix(part);
        }
    }

    /// <summary>The Antigravity CLI's script install: the app downloads the build, checks its hash and swaps the binary.</summary>
    public sealed record ReplaceAgy(string Executable) : SwitchPlan;

    /// <summary>
    ///     An agent's own installer has no uninstaller: the CLI removes these files and folders itself (
    ///     <see cref="UninstallPlans" />).
    /// </summary>
    public sealed record RemoveFiles(IReadOnlyList<string> Paths) : SwitchPlan
    {
        public string Display => string.Join(", ", Paths);
    }

    public sealed record Unsupported(SwitchBlock Reason, string? Tool = null) : SwitchPlan;
}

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
    public const string CodexInstallSh = "https://chatgpt.com/codex/install.sh";
    public const string CodexInstallPs1 = "https://chatgpt.com/codex/install.ps1";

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
                    $"$env:CODEX_RELEASE='{target}'; irm {CodexInstallPs1} | iex")
                : Run("/bin/sh", "-c", $"curl -fsSL {CodexInstallSh} | sh -s -- --release {target}"),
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