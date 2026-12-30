"""Ready-made configurations of each agent, from the modes and flags its own help documents
(Domain/Launch/LaunchPresets.cs).

They fill an agent's list until the user has configurations of their own (none is the default, so nothing changes
until one is picked), and the "new configuration" picker offers them again. Names are product terms, so they are not
translated.
"""

from __future__ import annotations

from collections.abc import Mapping

from agents_toolkit.domain import agents
from agents_toolkit.protocol.models import AgentKind, AgentLaunchConfigs, LaunchArgument, LaunchConfig


def _preset(config_id: str, name: str, *flags: tuple[str, str | None]) -> LaunchConfig:
    return LaunchConfig(
        id=config_id,
        name=name,
        arguments=tuple(LaunchArgument(flag=flag, value=value) for flag, value in flags),
        environment=(),
    )


_CLAUDE: tuple[LaunchConfig, ...] = (
    _preset("plan", "Plan", ("--permission-mode", "plan")),
    _preset("accept-edits", "Accept edits", ("--permission-mode", "acceptEdits")),
    _preset("auto", "Auto", ("--permission-mode", "auto")),
    _preset("remote-control", "Remote Control", ("--remote-control", None)),
    _preset("opus-max", "Opus, max effort", ("--model", "opus"), ("--effort", "max")),
    _preset("worktree", "Worktree", ("--worktree", None)),
    _preset("safe-mode", "Safe mode", ("--safe-mode", None)),
    _preset("debug", "Debug", ("--verbose", None), ("--debug", None)),
    _preset("skip-permissions", "Skip permissions (sandbox)", ("--dangerously-skip-permissions", None)),
)

_CODEX: tuple[LaunchConfig, ...] = (
    _preset("read-only", "Read-only", ("--sandbox", "read-only"), ("--ask-for-approval", "on-request")),
    _preset(
        "workspace-write", "Workspace write", ("--sandbox", "workspace-write"), ("--ask-for-approval", "on-request")
    ),
    _preset("auto-review", "Auto review", ("--sandbox", "workspace-write"), ("--approve-for-me", None)),
    _preset("web-search", "Web search", ("--search", None)),
    _preset("keep-scrollback", "Keep scrollback", ("--no-alt-screen", None)),
    _preset("full-access", "Full access (sandboxed machine)", ("--dangerously-bypass-approvals-and-sandbox", None)),
)

_ANTIGRAVITY: tuple[LaunchConfig, ...] = (
    _preset("plan", "Plan", ("--mode", "plan")),
    _preset("accept-edits", "Accept edits", ("--mode", "accept-edits")),
    _preset("auto", "Auto", ("--mode", "auto")),
    _preset("sandbox", "Sandbox", ("--sandbox", None)),
    _preset("remote-control", "Remote Control", ("--remote-control", None)),
    _preset("max-effort", "Max effort", ("--effort", "max")),
    _preset("skip-permissions", "Skip permissions", ("--dangerously-skip-permissions", None)),
)


def presets_for(agent: AgentKind) -> tuple[LaunchConfig, ...]:
    """LaunchPresets.For: the agent's presets."""
    match agent:
        case AgentKind.CODEX:
            return _CODEX
        case AgentKind.ANTIGRAVITY:
            return _ANTIGRAVITY
        case _:
            return _CLAUDE


def all_presets() -> Mapping[AgentKind, AgentLaunchConfigs]:
    """LaunchPresets.All: every agent's presets, none of them the default: what a new user's list holds."""
    return {
        agent: AgentLaunchConfigs(items=presets_for(agent), default_id=None, subscriptions={}) for agent in agents.ALL
    }
