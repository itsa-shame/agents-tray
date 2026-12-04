using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Services.Installations.Models;

/// <summary>One scan of the machine: every agent's installs and whether its updates are frozen.</summary>
public sealed record VersionsSnapshot(
    IReadOnlyList<AgentInstalls> Installs,
    IReadOnlyDictionary<AgentKind, FreezeState> Freezes)
{
    public static readonly VersionsSnapshot Empty = new([], new Dictionary<AgentKind, FreezeState>());

    public AgentInstalls For(AgentKind agent)
    {
        return Installs.FirstOrDefault(installs => installs.Agent == agent) ?? AgentInstalls.None(agent);
    }

    public FreezeState FreezeOf(AgentKind agent)
    {
        return Freezes.GetValueOrDefault(agent) ?? new FreezeState(false, []);
    }

    /// <summary>A copy with these agents' freezes set (as applied, before a scan reads them back).</summary>
    public VersionsSnapshot WithFreezes(IReadOnlyDictionary<AgentKind, bool> freezes)
    {
        return this with
        {
            Freezes = AgentKinds.All
                .Where(agent => Freezes.ContainsKey(agent) || freezes.ContainsKey(agent))
                .ToDictionary(agent => agent,
                    agent => freezes.TryGetValue(agent, out var frozen)
                        ? FreezeOf(agent) with { IsFrozen = frozen }
                        : FreezeOf(agent))
        };
    }

    /// <summary>A short line per agent for the log: method, version and executable of each install.</summary>
    public IEnumerable<string> LogLines()
    {
        return Installs.Select(installs =>
            $"{AgentKinds.Code(installs.Agent)}: " + (installs.IsEmpty
                ? "not installed"
                : string.Join("; ",
                    installs.Installs.Select(install =>
                        $"{install.Method} {install.Version ?? "?"} {install.Executable}"))));
    }
}