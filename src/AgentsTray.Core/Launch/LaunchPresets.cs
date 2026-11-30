using AgentsTray.Core.Agents;
using AgentsTray.Core.Sessions.Codex;
using AgentsTray.Core.Versions;

namespace AgentsTray.Core.Launch;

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

/// <summary>A variable the tray itself sets in an agent's process, and when.</summary>
public enum TrayVariableWhen
{
    /// <summary>For a subscription besides the agent's main one.</summary>
    OtherSubscription,

    /// <summary>For every launch from the tray.</summary>
    Always,

    /// <summary>While the agent's updates are frozen (Installations).</summary>
    Frozen
}

/// <summary>A variable the tray sets for the session: its name, the value as the page shows it (a secret is hidden), when.</summary>
public sealed record TrayVariable(string Name, string Value, TrayVariableWhen When, bool IsSecret = false)
{
    public string HelpKey => "TrayVariable" + KnownFlags.Pascal(Name);
}

/// <summary>
///     The variables the tray sets in an agent's process itself, which a configuration may not set: the subscription's
///     token
///     and id (Claude), its Codex folder, and for the Antigravity CLI the SSH marker that keeps a subscription's sign-in
///     in a
///     file of its folder and the update freeze. They exist only in that session's process: nothing saves them, and they
///     are gone when the session ends.
/// </summary>
public static class TrayVariables
{
    public static IReadOnlyList<TrayVariable> For(AgentKind agent, string codexHomeExample)
    {
        return agent switch
        {
            AgentKind.Codex =>
            [
                new TrayVariable(CodexSessionScanner.HomeVariable, codexHomeExample,
                    TrayVariableWhen.OtherSubscription)
            ],
            AgentKind.Antigravity =>
            [
                new TrayVariable(AgentCommand.SshVariable, AgentCommand.SshValue, TrayVariableWhen.OtherSubscription),
                new TrayVariable(UpdateFreeze.AgyVariable, "true", TrayVariableWhen.Frozen)
            ],
            _ =>
            [
                new TrayVariable(ClaudeCommand.TokenVariable, "••••••••", TrayVariableWhen.OtherSubscription, true),
                new TrayVariable(ClaudeCommand.AccountVariable, "<subscription>", TrayVariableWhen.Always)
            ]
        };
    }
}