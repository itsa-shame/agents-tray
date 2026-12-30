"""The flags and environment variables each agent documents for interactive sessions, and the ones a configuration
may not hold (Domain/Launch/Configurations/KnownFlags.cs, FlagSpec.cs, FlagKind.cs, EnvSpec.cs).

Reserved: the ones the tray sets itself or that make no sense for a session it starts (resume, print mode, the
working folder, the subscription).
"""

from __future__ import annotations

import enum
import re
from dataclasses import dataclass

from agents_toolkit.domain import agents, launch_names
from agents_toolkit.domain.text import fold, lower_invariant, upper_invariant
from agents_toolkit.protocol.models import AgentKind


class FlagKind(enum.StrEnum):
    """How a flag takes its value: none (a switch), any text, one of fixed choices, or a text that may be left out."""

    SWITCH = "switch"
    VALUE = "value"
    CHOICE = "choice"
    OPTIONAL = "optional"
    """`--remote-control [name]`: alone, or with its value joined as `--flag=value`."""


@dataclass(frozen=True, slots=True, kw_only=True)
class FlagSpec:
    """A flag of an agent's CLI the configurations page offers, from the agent's own `--help`; `dangerous` turns
    safety checks off (the page marks it)."""

    flag: str
    kind: FlagKind
    choices: tuple[str, ...] = ()
    dangerous: bool = False

    def help_key(self, agent: AgentKind) -> str:
        """The resource with the flag's description: "Flag" + agent + the flag in Pascal case."""
        return "Flag" + agents.display_name(agent) + pascal(self.flag)


@dataclass(frozen=True, slots=True, kw_only=True)
class EnvSpec:
    """An environment variable of an agent the page offers, from its documentation."""

    name: str

    @property
    def help_key(self) -> str:
        return "Env" + pascal(self.name)


def _switch(flag: str, dangerous: bool = False) -> FlagSpec:
    return FlagSpec(flag=flag, kind=FlagKind.SWITCH, dangerous=dangerous)


def _value(flag: str) -> FlagSpec:
    return FlagSpec(flag=flag, kind=FlagKind.VALUE)


def _optional(flag: str) -> FlagSpec:
    return FlagSpec(flag=flag, kind=FlagKind.OPTIONAL)


def _choice(flag: str, *choices: str) -> FlagSpec:
    return FlagSpec(flag=flag, kind=FlagKind.CHOICE, choices=choices)


_EFFORTS = ("low", "medium", "high", "xhigh", "max")

_CLAUDE: tuple[FlagSpec, ...] = (
    _value("--model"),
    _choice("--permission-mode", "acceptEdits", "auto", "bypassPermissions", "manual", "dontAsk", "plan"),
    _choice("--effort", *_EFFORTS),
    _value("--fallback-model"),
    _value("--agent"),
    _value("--add-dir"),
    _value("--allowed-tools"),
    _value("--disallowed-tools"),
    _value("--append-system-prompt"),
    _value("--mcp-config"),
    _switch("--strict-mcp-config"),
    _value("--settings"),
    _optional("--remote-control"),
    _value("--remote-control-session-name-prefix"),
    _value("--name"),
    _optional("--worktree"),
    _switch("--ide"),
    _switch("--chrome"),
    _switch("--verbose"),
    _optional("--debug"),
    _switch("--safe-mode"),
    _switch("--allow-dangerously-skip-permissions", True),
    _switch("--dangerously-skip-permissions", True),
)

_CODEX: tuple[FlagSpec, ...] = (
    _value("--model"),
    _value("--profile"),
    _choice("--sandbox", "read-only", "workspace-write", "danger-full-access"),
    _choice("--ask-for-approval", "on-request", "never"),
    _switch("--approve-for-me"),
    _switch("--search"),
    _value("--add-dir"),
    _value("--config"),
    _value("--enable"),
    _value("--disable"),
    _switch("--oss"),
    _choice("--local-provider", "lmstudio", "ollama"),
    _switch("--no-alt-screen"),
    _switch("--no-daemon"),
    _switch("--dangerously-bypass-approvals-and-sandbox", True),
)

_ANTIGRAVITY: tuple[FlagSpec, ...] = (
    _value("--model"),
    _choice("--mode", "accept-edits", "auto", "plan"),
    _choice("--effort", *_EFFORTS),
    _value("--agent"),
    _value("--add-dir"),
    _value("--project"),
    _switch("--new-project"),
    _switch("--sandbox"),
    _switch("--remote-control"),
    _value("--settings"),
    _value("--log-file"),
    _switch("--dangerously-skip-permissions", True),
)

_CLAUDE_ENVIRONMENT: tuple[EnvSpec, ...] = tuple(
    EnvSpec(name=name)
    for name in (
        "ANTHROPIC_MODEL",
        "CLAUDE_CODE_SUBAGENT_MODEL",
        "CLAUDE_CODE_MAX_OUTPUT_TOKENS",
        "MAX_THINKING_TOKENS",
        "MAX_MCP_OUTPUT_TOKENS",
        "BASH_DEFAULT_TIMEOUT_MS",
        "BASH_MAX_TIMEOUT_MS",
        "MCP_TIMEOUT",
        "DISABLE_TELEMETRY",
        "HTTPS_PROXY",
    )
)

# Flags the tray handles (resume, the folder) or that end the session at once (print mode, help, version); exact case.
# fmt: off
_RESERVED_FLAGS: dict[AgentKind, frozenset[str]] = {
    AgentKind.CLAUDE: frozenset(
        {
            "--resume", "-r", "--continue", "-c", "--print", "-p", "--session-id", "--fork-session", "--bg",
            "--background", "--desktop", "--cloud", "--teleport", "--from-pr", "--output-format", "--input-format",
            "--version", "-v", "--help", "-h",
        }
    ),
    AgentKind.CODEX: frozenset({"--cd", "-C", "--remote", "--image", "-i", "--version", "-V", "--help", "-h"}),
    AgentKind.ANTIGRAVITY: frozenset(
        {
            "--conversation", "-r", "--resume", "--continue", "-c", "--print", "-p", "--prompt",
            "--prompt-interactive", "-i", "--output-format", "--input-format", "--json-schema", "--print-timeout",
            "--disable-slash-commands", launch_names.GEMINI_DIR_FLAG,
        }
    ),
}
# fmt: on

# Variables the tray sets (the subscription, the update freeze) or that mark an agent's own child processes; case aside.
_RESERVED_VARIABLES: frozenset[str] = frozenset(
    fold(name)
    for name in (
        launch_names.CLAUDE_TOKEN_VARIABLE,
        launch_names.CLAUDE_CONFIG_DIR_VARIABLE,
        launch_names.CLAUDE_CHROME_VARIABLE,
        launch_names.TRAY_ACCOUNT_VARIABLE,
        launch_names.CODEX_HOME_VARIABLE,
        launch_names.SSH_VARIABLE,
        "SSH_CLIENT",
        "SSH_TTY",
        launch_names.AGY_AUTO_UPDATE_VARIABLE,
        "DISABLE_AUTOUPDATER",
        "DISABLE_UPDATES",
        "PATH",
        "CLAUDECODE",
        "CLAUDE_PID",
        "CLAUDE_CODE_SESSION_ID",
        "CLAUDE_CODE_CHILD_SESSION",
        "CODEX_THREAD_ID",
        "CODEX_SESSION_ID",
        "CODEX_SANDBOX",
    )
)

_NAME_PARTS = re.compile(r"[-_]")


def flags_for(agent: AgentKind) -> tuple[FlagSpec, ...]:
    """KnownFlags.For: the agent's flags, in the page's order."""
    match agent:
        case AgentKind.CODEX:
            return _CODEX
        case AgentKind.ANTIGRAVITY:
            return _ANTIGRAVITY
        case _:
            return _CLAUDE


def environment_for(agent: AgentKind) -> tuple[EnvSpec, ...]:
    """The variables the page offers: Claude's documented ones; none for the other agents."""
    return _CLAUDE_ENVIRONMENT if agent == AgentKind.CLAUDE else ()


def find(agent: AgentKind, flag: str) -> FlagSpec | None:
    return next((spec for spec in flags_for(agent) if spec.flag == flag), None)


def is_reserved_flag(agent: AgentKind, flag: str) -> bool:
    """Whether the flag (its part before "=") is one the tray handles or that ends the session at once."""
    return flag.split("=", maxsplit=1)[0] in _RESERVED_FLAGS[agent]


def is_reserved_variable(name: str) -> bool:
    return fold(name) in _RESERVED_VARIABLES


def pascal(name: str) -> str:
    """`--permission-mode` -> `PermissionMode`, `MAX_THINKING_TOKENS` -> `MaxThinkingTokens`."""
    parts = [part for part in _NAME_PARTS.split(name) if part]
    return "".join(upper_invariant(part[0]) + lower_invariant(part[1:]) for part in parts)
