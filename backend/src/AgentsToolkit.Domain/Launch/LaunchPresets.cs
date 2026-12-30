using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Launch;

/// <summary>
///     Ready-made configurations of each agent, from the modes and flags its own help documents: they fill an agent's list
///     until the user has configurations of their own (none is the default, so nothing changes until one is picked), and
///     the
///     "new configuration" picker offers them again. Names are product terms, so they are not translated.
/// </summary>
public static class LaunchPresets
{
    private static readonly IReadOnlyList<LaunchConfig> Claude =
    [
        Preset("plan", "Plan", ("--permission-mode", "plan")),
        Preset("accept-edits", "Accept edits", ("--permission-mode", "acceptEdits")),
        Preset("auto", "Auto", ("--permission-mode", "auto")),
        Preset("remote-control", "Remote Control", ("--remote-control", null)),
        Preset("opus-max", "Opus, max effort", ("--model", "opus"), ("--effort", "max")),
        Preset("worktree", "Worktree", ("--worktree", null)),
        Preset("safe-mode", "Safe mode", ("--safe-mode", null)),
        Preset("debug", "Debug", ("--verbose", null), ("--debug", null)),
        Preset("skip-permissions", "Skip permissions (sandbox)", ("--dangerously-skip-permissions", null))
    ];

    private static readonly IReadOnlyList<LaunchConfig> Codex =
    [
        Preset("read-only", "Read-only", ("--sandbox", "read-only"), ("--ask-for-approval", "on-request")),
        Preset("workspace-write", "Workspace write", ("--sandbox", "workspace-write"),
            ("--ask-for-approval", "on-request")),
        Preset("auto-review", "Auto review", ("--sandbox", "workspace-write"), ("--approve-for-me", null)),
        Preset("web-search", "Web search", ("--search", null)),
        Preset("keep-scrollback", "Keep scrollback", ("--no-alt-screen", null)),
        Preset("full-access", "Full access (sandboxed machine)", ("--dangerously-bypass-approvals-and-sandbox", null))
    ];

    private static readonly IReadOnlyList<LaunchConfig> Antigravity =
    [
        Preset("plan", "Plan", ("--mode", "plan")),
        Preset("accept-edits", "Accept edits", ("--mode", "accept-edits")),
        Preset("auto", "Auto", ("--mode", "auto")),
        Preset("sandbox", "Sandbox", ("--sandbox", null)),
        Preset("remote-control", "Remote Control", ("--remote-control", null)),
        Preset("max-effort", "Max effort", ("--effort", "max")),
        Preset("skip-permissions", "Skip permissions", ("--dangerously-skip-permissions", null))
    ];

    /// <summary>Every agent's presets, none of them the default: what a new user's list holds.</summary>
    public static LaunchConfigs All =>
        AgentKinds.All.Aggregate(LaunchConfigs.None,
            (configs, agent) => configs.With(agent, new AgentLaunchConfigs(For(agent), null)));

    public static IReadOnlyList<LaunchConfig> For(AgentKind agent)
    {
        return agent switch
        {
            AgentKind.Codex => Codex,
            AgentKind.Antigravity => Antigravity,
            _ => Claude
        };
    }

    private static LaunchConfig Preset(string id, string name, params (string Flag, string? Value)[] flags)
    {
        return new LaunchConfig(id, name, flags.Select(flag => new LaunchArgument(flag.Flag, flag.Value)).ToList(), []);
    }
}
