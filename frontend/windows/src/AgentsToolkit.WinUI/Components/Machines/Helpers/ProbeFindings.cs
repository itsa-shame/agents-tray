using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.WinUI.Common.Text;
using AgentsToolkit.WinUI.Components.Machines.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Machines.Helpers;

/// <summary>
///     What a probe found, as the Add machine window's check lists it (docs/remote-agents/PLAN.md, Setting a machine up,
///     step 3): the system, how the login reaches root, the free space, and what setup will install — the packages the
///     server lacks, the tray's server part and the agents chosen. What a probe could not tell is left out.
/// </summary>
public static class ProbeFindings
{
    private const long BytesPerMegabyte = 1024 * 1024;

    public static IReadOnlyList<ProbeFinding> Of(MachineProbe probe, IReadOnlyList<AgentKind> agents, Texts texts)
    {
        var findings = new List<ProbeFinding>();
        if (SystemText(probe) is { } system) findings.Add(new ProbeFinding(texts.FindingSystem, system));
        if (probe.RootAccess is { } root) findings.Add(new ProbeFinding(texts.FindingRoot, texts.RootAccessText(root)));
        if (probe.FreeMegabytes > 0)
            findings.Add(new ProbeFinding(texts.FindingSpace,
                Formatting.Size(probe.FreeMegabytes * BytesPerMegabyte, texts.Language)));

        findings.Add(new ProbeFinding(texts.FindingInstall, InstallText(probe, agents, texts)));
        return findings;
    }

    /// <summary>"Ubuntu 26.04 LTS (x86_64)": the release's own name, else its id and version; the processor after it.</summary>
    public static string? SystemText(MachineProbe probe)
    {
        var name = probe.OsName is { Length: > 0 } pretty
            ? pretty
            : string.Join(' ', new[] { probe.OsId, probe.OsVersion }.Where(part => !string.IsNullOrEmpty(part)));
        if (name.Length == 0) return probe.Cpu;

        return probe.Cpu is { Length: > 0 } cpu ? $"{name} ({cpu})" : name;
    }

    /// <summary>"packages: tmux, git; the tray's server part (account agents-toolkit); Claude Code, Codex".</summary>
    public static string InstallText(MachineProbe probe, IReadOnlyList<AgentKind> agents, Texts texts)
    {
        var parts = new List<string>();
        if (probe.MissingPackages.Count > 0)
            parts.Add(Texts.Fill(texts.InstallPackages, string.Join(", ", probe.MissingPackages)));

        parts.Add(texts.InstallServerPart);
        if (agents.Count > 0) parts.Add(string.Join(", ", agents.Select(AgentKinds.DisplayName)));
        return string.Join("; ", parts);
    }
}
