using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Domain.Installations;

/// <summary>Every install of one agent found on the machine, in the order they were found.</summary>
/// <param name="OnPath">What a terminal runs for the agent's command: the first match on PATH, or null.</param>
public sealed record AgentInstalls(AgentKind Agent, IReadOnlyList<AgentInstall> Installs, string? OnPath)
{
    /// <summary>The Codex app-server daemon package's version (it updates itself); null for other agents or without one.</summary>
    public string? DaemonVersion { get; init; }

    /// <summary>The machine the installs were found on; null = this computer.</summary>
    public string? MachineId { get; init; }

    public bool IsEmpty => Installs.Count == 0;

    /// <summary>
    ///     The install the tray runs while none is chosen, as the locator picks it: the agent's own installer's place
    ///     (Claude native, Codex standalone, the agy script), else what PATH runs, else the first one found.
    /// </summary>
    public AgentInstall? Default =>
        Installs.FirstOrDefault(install =>
            install.Method is InstallMethod.Native or InstallMethod.Standalone or InstallMethod.Script)
        ?? Installs.FirstOrDefault(install => OnPath is not null && SamePath(install.Executable, OnPath))
        ?? Installs.FirstOrDefault();

    public AgentInstall? Find(string? executable)
    {
        return executable is null ? null : Installs.FirstOrDefault(install => SamePath(install.Executable, executable));
    }

    /// <summary>The install the tray runs: the one chosen on the versions page while it still exists, else the default.</summary>
    public AgentInstall? Chosen(AppConfig config)
    {
        return Find(config.Versions.For(Agent).Install) ?? Default;
    }

    public static AgentInstalls None(AgentKind agent)
    {
        return new AgentInstalls(agent, [], null);
    }

    /// <summary>Paths compare without case on Windows and macOS (their usual file systems), with it on Linux.</summary>
    public static bool SamePath(string first, string second)
    {
        return string.Equals(Normalize(first), Normalize(second),
            OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
    }

    public static string Normalize(string path)
    {
        return path.TrimEnd('\\', '/');
    }
}