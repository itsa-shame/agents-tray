"""The coding-agent CLIs the tray knows (Domain/Agents/AgentKind.cs: AgentKinds)."""

from __future__ import annotations

from collections.abc import Sequence

from agents_tray.protocol.models import AgentKind

ALL: tuple[AgentKind, ...] = (AgentKind.CLAUDE, AgentKind.CODEX, AgentKind.ANTIGRAVITY)

_CODES = {AgentKind.CLAUDE: "claude", AgentKind.CODEX: "codex", AgentKind.ANTIGRAVITY: "antigravity"}
_DISPLAY_NAMES = {AgentKind.CLAUDE: "Claude", AgentKind.CODEX: "Codex", AgentKind.ANTIGRAVITY: "Antigravity"}
_COMMAND_NAMES = {AgentKind.CLAUDE: "claude", AgentKind.CODEX: "codex", AgentKind.ANTIGRAVITY: "agy"}


def code(kind: AgentKind) -> str:
    """The code stored in the settings and used on the CLI's command line."""
    return _CODES[kind]


def parse(text: str | None) -> AgentKind | None:
    match (text or "").strip().lower():
        case "claude":
            return AgentKind.CLAUDE
        case "codex":
            return AgentKind.CODEX
        case "antigravity" | "agy":
            return AgentKind.ANTIGRAVITY
        case _:
            return None


def display_name(kind: AgentKind) -> str:
    """The product name the card shows; not translated."""
    return _DISPLAY_NAMES[kind]


def command_name(kind: AgentKind) -> str:
    """The command name, as the user would type it."""
    return _COMMAND_NAMES[kind]


def login_id(kind: AgentKind) -> str:
    """The id of an agent's own login: the main Codex and Antigravity accounts."""
    return code(kind)


def has_subscriptions(kind: AgentKind) -> bool:
    """Whether the agent can run on more than one subscription: every agent the tray knows."""
    return kind in ALL


def has_folders(kind: AgentKind) -> bool:
    """Whether a subscription besides the main one can live in a folder of its own: every agent (Claude's in a
    CLAUDE_CONFIG_DIR folder)."""
    return kind in (AgentKind.CLAUDE, AgentKind.CODEX, AgentKind.ANTIGRAVITY)


def has_tokens(kind: AgentKind) -> bool:
    """Whether a subscription can also be a setup token run on the main folder (Claude)."""
    return kind == AgentKind.CLAUDE


def launch_default(chosen: AgentKind, installed: Sequence[AgentKind]) -> AgentKind:
    """The agent "New agent" starts without a tile: the chosen one while installed, else the first installed one."""
    return chosen if not installed or chosen in installed else installed[0]
