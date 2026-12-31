"""The keys of what a settings search can mark: a section, or one agent, tile or shortcut row
(UI/Components/Settings/Models/SettingsKeys.cs)."""

from __future__ import annotations

from traika_client.domain import hotkeys
from traika_client.protocol.models import HotkeyAction

LANGUAGE = "language"
DATA_FOLDER = "dataFolder"
SUBSCRIPTIONS = "subscriptions"
DEFAULT_FOLDER = "defaultFolder"
TERMINAL = "terminal"
TERMINAL_APP = "terminalApp"
SHORTCUTS = "shortcuts"
TILE_VIEW = "tileView"
TILES = "tiles"
HISTORY_FOLDERS = "historyFolders"
INSTALLS = "installs"
FREEZE = "freeze"
CONFIGURATIONS = "configurations"
MCP = "mcp"
TELEMETRY = "telemetry"
METHODS = "methods"
MACHINES = "machines"
MEMORY = "memory"
TOOLKIT = "toolkit"


def agent(account_id: str) -> str:
    """A subscription's row on the agents page."""
    return "agent:" + account_id


def tile(account_id: str) -> str:
    """A subscription's row on the tiles page."""
    return "tile:" + account_id


def shortcut(action: HotkeyAction) -> str:
    return "shortcut:" + hotkeys.action_code(action)
