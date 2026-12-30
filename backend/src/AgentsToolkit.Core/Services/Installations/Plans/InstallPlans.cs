using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Abstractions;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Core.Services.Installations.Plans;

/// <summary>
///     How an agent that is not installed gets installed, by each method its documentation gives: the agent's own
///     installer (Claude Code's native installer, Codex's standalone installer, the Antigravity CLI's install script:
///     fetched with curl and run by bash or sh, or by PowerShell on Windows), npm (Claude Code, Codex), Homebrew's cask
///     (macOS) or WinGet (Windows); the agent says which package, cask, id and scripts (<see cref="IAgentInstallation" />).
///     The command runs in a visible terminal through <c>agents-toolkit-cli install</c>, so its questions and progress are
///     the user's to see. Every command is fixed: nothing from outside reaches it.
/// </summary>
public static class InstallPlans
{
    /// <summary>The methods offered for the agent on <paramref name="os" />, its own installer first.</summary>
    public static IReadOnlyList<InstallMethod> Methods(IAgentInstallation agent, HostOs os)
    {
        var methods = new List<InstallMethod> { agent.OwnMethod };
        if (agent.NpmPackage is not null) methods.Add(InstallMethod.Npm);

        if (os == HostOs.MacOS) methods.Add(InstallMethod.Homebrew);

        if (os == HostOs.Windows) methods.Add(InstallMethod.WinGet);

        return methods;
    }

    /// <summary>
    ///     The command that installs the agent with <paramref name="method" />, or why it cannot run here: the tool it needs
    ///     is not found (<paramref name="findTool" /> resolves a tool's name to its full path), or the method is not one of
    ///     <see cref="Methods" />.
    /// </summary>
    public static SwitchPlan For(IAgentInstallation agent, InstallMethod method, HostOs os,
        Func<string, string?> findTool)
    {
        if (!Methods(agent, os).Contains(method)) return new SwitchPlan.Unsupported(SwitchBlock.UnknownInstall);

        return method switch
        {
            InstallMethod.Npm => SwitchPlans.WithTool(findTool, "npm",
                npm => SwitchPlans.Run(npm, "install", "--global", agent.NpmPackage!)),
            InstallMethod.Homebrew => SwitchPlans.WithTool(findTool, "brew",
                brew => SwitchPlans.Run(brew, "install", "--cask", agent.HomebrewCask)),
            InstallMethod.WinGet => SwitchPlans.WithTool(findTool, "winget",
                winget => SwitchPlans.Run(winget, "install", "--id", agent.WinGetId, "--exact")),
            _ => OwnInstaller(agent.Installer, os, findTool)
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
    ///     <c>curl -fsSL &lt;url&gt; | &lt;runner&gt;</c> through <c>/bin/sh</c>, which every macOS and Linux has.
    /// </summary>
    private static SwitchPlan OwnInstaller(InstallerScripts scripts, HostOs os, Func<string, string?> findTool)
    {
        if (os == HostOs.Windows)
            return SwitchPlans.WithTool(findTool, "powershell", powershell =>
                SwitchPlans.Run(powershell, "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command",
                    $"irm {Machine.Current.Url(scripts.PowerShell)} | iex"));

        return SwitchPlans.WithTool(findTool, "curl", _ => SwitchPlans.WithTool(findTool, scripts.Runner, _ =>
            SwitchPlans.Run("/bin/sh", "-c",
                $"curl -fsSL {Machine.Current.Url(scripts.Shell)} | {scripts.Runner}")));
    }
}