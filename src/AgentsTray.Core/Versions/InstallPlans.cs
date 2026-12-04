using AgentsTray.Core.Platform;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Versions;

/// <summary>
///     How an agent that is not installed gets installed, by each method its documentation gives: the agent's own
///     installer
///     (Claude Code's native installer, Codex's standalone installer, the Antigravity CLI's install script: fetched with
///     curl
///     and run by bash or sh, or by PowerShell on Windows), npm (Claude Code, Codex), Homebrew's cask (macOS) or WinGet
///     (Windows). The command runs in a visible terminal through <c>agents-tray-cli install</c>, so its questions and
///     progress
///     are the user's to see. Every command is fixed: nothing from outside reaches it.
/// </summary>
public static class InstallPlans
{
    public const string ClaudeInstallSh = "https://claude.ai/install.sh";
    public const string ClaudeInstallPs1 = "https://claude.ai/install.ps1";
    public const string AgyInstallSh = "https://antigravity.google/cli/install.sh";
    public const string AgyInstallPs1 = "https://antigravity.google/cli/install.ps1";

    /// <summary>The methods offered for <paramref name="agent" /> on <paramref name="os" />, the agent's own installer first.</summary>
    public static IReadOnlyList<InstallMethod> Methods(AgentKind agent, HostOs os)
    {
        var methods = new List<InstallMethod> { Own(agent) };
        if (Package(agent) is not null) methods.Add(InstallMethod.Npm);

        if (os == HostOs.MacOS) methods.Add(InstallMethod.Homebrew);

        if (os == HostOs.Windows) methods.Add(InstallMethod.WinGet);

        return methods;
    }

    /// <summary>The agent's own installer, the one its documentation recommends.</summary>
    public static InstallMethod Own(AgentKind agent)
    {
        return agent switch
        {
            AgentKind.Codex => InstallMethod.Standalone,
            AgentKind.Antigravity => InstallMethod.Script,
            _ => InstallMethod.Native
        };
    }

    /// <summary>
    ///     The command that installs <paramref name="agent" /> with <paramref name="method" />, or why it cannot run here: the
    ///     tool it needs is not found (<paramref name="findTool" /> resolves a tool's name to its full path), or the method is
    ///     not one of <see cref="Methods" />.
    /// </summary>
    public static SwitchPlan For(AgentKind agent, InstallMethod method, HostOs os, Func<string, string?> findTool)
    {
        if (!Methods(agent, os).Contains(method)) return new SwitchPlan.Unsupported(SwitchBlock.UnknownInstall);

        return method switch
        {
            InstallMethod.Npm => SwitchPlans.WithTool(findTool, "npm",
                npm => SwitchPlans.Run(npm, "install", "--global", Package(agent)!)),
            InstallMethod.Homebrew => SwitchPlans.WithTool(findTool, "brew",
                brew => SwitchPlans.Run(brew, "install", "--cask", Cask(agent))),
            InstallMethod.WinGet => SwitchPlans.WithTool(findTool, "winget",
                winget => SwitchPlans.Run(winget, "install", "--id", WinGetId(agent), "--exact")),
            _ => OwnInstaller(agent, os, findTool)
        };
    }

    /// <summary>The method's code on the CLI's command line (<c>--method native</c>).</summary>
    public static string Code(InstallMethod method)
    {
        return method.ToString().ToLowerInvariant();
    }

    /// <summary>A method's code back, or null for anything else.</summary>
    public static InstallMethod? Parse(string? code)
    {
        return Enum.TryParse<InstallMethod>(code, true, out var method) && Enum.IsDefined(method) &&
               Code(method) == code?.ToLowerInvariant()
            ? method
            : null;
    }

    /// <summary>
    ///     The agent's own installer script: <c>irm &lt;url&gt; | iex</c> in PowerShell on Windows, else
    ///     <c>curl -fsSL &lt;url&gt; | bash</c>
    ///     (Codex's script asks for <c>sh</c>) through <c>/bin/sh</c>, which every macOS and Linux has.
    /// </summary>
    private static SwitchPlan OwnInstaller(AgentKind agent, HostOs os, Func<string, string?> findTool)
    {
        if (os == HostOs.Windows)
        {
            var ps1 = agent switch
            {
                AgentKind.Codex => SwitchPlans.CodexInstallPs1, AgentKind.Antigravity => AgyInstallPs1,
                _ => ClaudeInstallPs1
            };
            return SwitchPlans.WithTool(findTool, "powershell", powershell =>
                SwitchPlans.Run(powershell, "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command",
                    $"irm {ps1} | iex"));
        }

        var (sh, runner) = agent switch
        {
            AgentKind.Codex => (SwitchPlans.CodexInstallSh, "sh"),
            AgentKind.Antigravity => (AgyInstallSh, "bash"),
            _ => (ClaudeInstallSh, "bash")
        };
        return SwitchPlans.WithTool(findTool, "curl", _ => SwitchPlans.WithTool(findTool, runner, _ =>
            SwitchPlans.Run("/bin/sh", "-c", $"curl -fsSL {sh} | {runner}")));
    }

    private static string? Package(AgentKind agent)
    {
        return agent switch
        {
            AgentKind.Claude => InstallScanner.ClaudePackage,
            AgentKind.Codex => InstallScanner.CodexPackage,
            _ => null
        };
    }

    private static string Cask(AgentKind agent)
    {
        return agent switch
        {
            AgentKind.Codex => "codex",
            AgentKind.Antigravity => "antigravity-cli",
            _ => "claude-code"
        };
    }

    private static string WinGetId(AgentKind agent)
    {
        return agent switch
        {
            AgentKind.Codex => "OpenAI.Codex",
            AgentKind.Antigravity => "Google.AntigravityCLI",
            _ => "Anthropic.ClaudeCode"
        };
    }
}