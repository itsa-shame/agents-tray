"""The settings tree's nodes, what a search finds and marks, and the keymap's folders
(UI/Components/Settings/Models/SettingsNode.cs, SettingsEntry.cs, SettingsMatch.cs, SettingsHighlight.cs,
ShortcutGroup.cs)."""

from __future__ import annotations

import enum
from collections.abc import Set
from dataclasses import dataclass

from agents_toolkit.presentation.settings import settings_keys as keys
from agents_toolkit.presentation.settings.page_ids import SettingsPageId


class ShortcutGroup(enum.Enum):
    """A folder of the keymap tree."""

    CARD = "card"
    AGENTS = "agents"


@dataclass(frozen=True, slots=True, kw_only=True)
class SettingsNode:
    """A node with its place in the tree: the section above it, its depth (0 = top level), whether it is a section."""

    page: SettingsPageId
    parent: SettingsPageId | None
    depth: int
    is_group: bool


@dataclass(frozen=True, slots=True, kw_only=True)
class SettingsEntry:
    """Something a search finds: a page's title (`key` None) or a marked section or row."""

    page: SettingsPageId
    key: str | None
    text: str


@dataclass(frozen=True, slots=True, kw_only=True)
class SettingsMatch:
    """What a search leaves, in navigation order: `pages` stay in the tree (the hits and the sections above them),
    `hits` found something themselves (a section whose title matched brings all its pages), `keys` are marked. An empty
    query keeps every page and marks nothing."""

    pages: tuple[SettingsPageId, ...]
    hits: tuple[SettingsPageId, ...]
    keys: frozenset[str]


NO_MATCH = SettingsMatch(pages=(), hits=(), keys=frozenset())
"""SettingsMatch.None."""


@dataclass(frozen=True, slots=True, kw_only=True)
class SettingsHighlight:
    """Which sections a search marks (their titles get the accent area behind them, a select its accent ring)."""

    language: bool = False
    data_folder: bool = False
    subscriptions: bool = False
    default_folder: bool = False
    terminal: bool = False
    terminal_app: bool = False
    shortcuts: bool = False
    tile_view: bool = False
    tiles: bool = False
    history_folders: bool = False
    installs: bool = False
    freeze: bool = False
    configurations: bool = False
    methods: bool = False
    mcp: bool = False
    telemetry: bool = False


def highlight_from(marked: Set[str]) -> SettingsHighlight:
    """SettingsHighlight.From: the sections whose keys a search marked."""
    return SettingsHighlight(
        language=keys.LANGUAGE in marked,
        data_folder=keys.DATA_FOLDER in marked,
        subscriptions=keys.SUBSCRIPTIONS in marked,
        default_folder=keys.DEFAULT_FOLDER in marked,
        terminal=keys.TERMINAL in marked,
        terminal_app=keys.TERMINAL_APP in marked,
        shortcuts=keys.SHORTCUTS in marked,
        tile_view=keys.TILE_VIEW in marked,
        tiles=keys.TILES in marked,
        history_folders=keys.HISTORY_FOLDERS in marked,
        installs=keys.INSTALLS in marked,
        freeze=keys.FREEZE in marked,
        configurations=keys.CONFIGURATIONS in marked,
        methods=keys.METHODS in marked,
        mcp=keys.MCP in marked,
        telemetry=keys.TELEMETRY in marked,
    )
