"""The settings tree's nodes and the platform's terminal setting (UI/Components/Settings/Models/SettingsPageId.cs,
TerminalSetting.cs)."""

from __future__ import annotations

import enum


class SettingsPageId(enum.Enum):
    """A node of the settings tree: a section (a group listing its pages) or a page of settings."""

    APPEARANCE = "appearance"
    LANGUAGE = "language"
    TILES = "tiles"
    SYSTEM = "system"
    AGENTS = "agents"
    SUBSCRIPTIONS = "subscriptions"
    VERSIONS = "versions"
    CONFIGURATIONS = "configurations"
    TELEMETRY = "telemetry"
    MEMORY = "memory"
    TOOLKIT = "toolkit"
    MCP = "mcp"
    MACHINES = "machines"
    LAUNCH = "launch"
    METHOD = "method"
    FOLDERS = "folders"
    TERMINAL = "terminal"
    TERMINAL_APP = "terminalApp"
    HISTORY = "history"
    SHORTCUTS = "shortcuts"


class TerminalSetting(enum.Enum):
    """Which terminal setting the platform has: NONE (macOS: always Terminal), WINDOWS_TERMINAL (a new window or a tab),
    EMULATOR (Linux: the terminal emulator to start agents in, the TerminalApp page)."""

    NONE = "none"
    WINDOWS_TERMINAL = "windowsTerminal"
    EMULATOR = "emulator"
