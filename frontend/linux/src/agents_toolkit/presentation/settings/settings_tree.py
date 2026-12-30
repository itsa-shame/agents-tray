"""The settings tree, like an IDE's: sections with pages under them, in navigation order (a section before its pages)
(UI/Components/Settings/Helpers/SettingsTree.cs). Pages the platform lacks are left out, and so is a section left
without pages."""

from __future__ import annotations

from collections.abc import Sequence
from dataclasses import dataclass

from agents_toolkit.presentation.settings.models import SettingsNode
from agents_toolkit.presentation.settings.page_ids import SettingsPageId, TerminalSetting


@dataclass(frozen=True, slots=True)
class _Definition:
    page: SettingsPageId
    parent: SettingsPageId | None
    is_group: bool


_DEFINITIONS: tuple[_Definition, ...] = (
    _Definition(SettingsPageId.APPEARANCE, None, True),
    _Definition(SettingsPageId.LANGUAGE, SettingsPageId.APPEARANCE, False),
    _Definition(SettingsPageId.TILES, SettingsPageId.APPEARANCE, False),
    _Definition(SettingsPageId.SYSTEM, SettingsPageId.APPEARANCE, False),
    _Definition(SettingsPageId.AGENTS, None, True),
    _Definition(SettingsPageId.SUBSCRIPTIONS, SettingsPageId.AGENTS, False),
    _Definition(SettingsPageId.VERSIONS, SettingsPageId.AGENTS, False),
    _Definition(SettingsPageId.CONFIGURATIONS, SettingsPageId.AGENTS, False),
    _Definition(SettingsPageId.TELEMETRY, SettingsPageId.AGENTS, False),
    _Definition(SettingsPageId.MEMORY, SettingsPageId.AGENTS, False),
    _Definition(SettingsPageId.TOOLKIT, SettingsPageId.AGENTS, False),
    _Definition(SettingsPageId.MCP, SettingsPageId.AGENTS, False),
    _Definition(SettingsPageId.MACHINES, None, False),
    _Definition(SettingsPageId.LAUNCH, None, True),
    _Definition(SettingsPageId.METHOD, SettingsPageId.LAUNCH, False),
    _Definition(SettingsPageId.FOLDERS, SettingsPageId.LAUNCH, False),
    _Definition(SettingsPageId.TERMINAL, SettingsPageId.LAUNCH, False),
    _Definition(SettingsPageId.TERMINAL_APP, SettingsPageId.LAUNCH, False),
    _Definition(SettingsPageId.HISTORY, None, False),
    _Definition(SettingsPageId.SHORTCUTS, None, False),
)


def nodes_for(terminal: TerminalSetting, shortcuts: bool) -> tuple[SettingsNode, ...]:
    """SettingsTree.For: the tree with the terminal page the platform has, if any, and the keyboard shortcuts page
    where the platform has global shortcuts."""

    def available(definition: _Definition) -> bool:
        match definition.page:
            case SettingsPageId.TERMINAL:
                return terminal == TerminalSetting.WINDOWS_TERMINAL
            case SettingsPageId.TERMINAL_APP:
                return terminal == TerminalSetting.EMULATOR
            case SettingsPageId.SHORTCUTS:
                return shortcuts
            case _:
                return True

    kept = [definition for definition in _DEFINITIONS if available(definition)]
    return tuple(
        SettingsNode(
            page=definition.page, parent=definition.parent, depth=_depth_of(definition), is_group=definition.is_group
        )
        for definition in kept
        if not definition.is_group or any(child.parent == definition.page for child in kept)
    )


def path(nodes: Sequence[SettingsNode], page: SettingsPageId) -> tuple[SettingsPageId, ...]:
    """The sections above `page` and the page itself, top first (the breadcrumbs); empty when absent."""
    if find(nodes, page) is None:
        return ()
    return (*reversed(ancestors(nodes, page)), page)


def ancestors(nodes: Sequence[SettingsNode], page: SettingsPageId) -> tuple[SettingsPageId, ...]:
    """The sections above `page`, its parent first."""
    found: list[SettingsPageId] = []
    node = find(nodes, page)
    parent = node.parent if node is not None else None
    while parent is not None:
        found.append(parent)
        above = find(nodes, parent)
        parent = above.parent if above is not None else None
    return tuple(found)


def children(nodes: Sequence[SettingsNode], page: SettingsPageId) -> tuple[SettingsPageId, ...]:
    """The pages right under a section, in navigation order."""
    return tuple(node.page for node in nodes if node.parent == page)


def first_page(nodes: Sequence[SettingsNode]) -> SettingsPageId:
    """The page the settings open on: the first one with settings of its own."""
    return next((node.page for node in nodes if not node.is_group), SettingsPageId.SUBSCRIPTIONS)


def find(nodes: Sequence[SettingsNode], page: SettingsPageId) -> SettingsNode | None:
    return next((node for node in nodes if node.page == page), None)


def _depth_of(definition: _Definition) -> int:
    depth = 0
    parent = definition.parent
    while parent is not None:
        depth += 1
        parent = next(item for item in _DEFINITIONS if item.page == parent).parent
    return depth
