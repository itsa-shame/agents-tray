"""The settings' navigation, like an IDE's (UI/Components/Settings/ViewModels/SettingsViewModel.Navigation.cs; ShowPage
from SettingsViewModel.Tiles.cs).

The tree (sections open or closed; a search opens them all), the tabs of the card (its pages without the sections),
the breadcrumbs of the selected page, the links a section's page lists, and back / forward through the pages shown
since the settings opened.
"""

from __future__ import annotations

from agents_toolkit.presentation.settings import settings_search, settings_tree
from agents_toolkit.presentation.settings.models import SettingsNode
from agents_toolkit.presentation.settings.page_ids import SettingsPageId
from agents_toolkit.presentation.settings.rows import SettingsCrumb, SettingsNavItem
from agents_toolkit.presentation.settings.vm_base import SettingsBase

_PAGE_FLAGS: tuple[tuple[str, SettingsPageId], ...] = (
    ("is_language_page", SettingsPageId.LANGUAGE),
    ("is_tiles_page", SettingsPageId.TILES),
    ("is_system_page", SettingsPageId.SYSTEM),
    ("is_subscriptions_page", SettingsPageId.SUBSCRIPTIONS),
    ("is_versions_page", SettingsPageId.VERSIONS),
    ("is_configurations_page", SettingsPageId.CONFIGURATIONS),
    ("is_memory_page", SettingsPageId.MEMORY),
    ("is_toolkit_page", SettingsPageId.TOOLKIT),
    ("is_mcp_page", SettingsPageId.MCP),
    ("is_telemetry_page", SettingsPageId.TELEMETRY),
    ("is_machines_page", SettingsPageId.MACHINES),
    ("is_method_page", SettingsPageId.METHOD),
    ("is_folders_page", SettingsPageId.FOLDERS),
    ("is_terminal_page", SettingsPageId.TERMINAL),
    ("is_terminal_app_page", SettingsPageId.TERMINAL_APP),
    ("is_history_page", SettingsPageId.HISTORY),
    ("is_shortcuts_page", SettingsPageId.SHORTCUTS),
)


class NavigationPart(SettingsBase):
    _back: tuple[SettingsPageId, ...]
    _forward: tuple[SettingsPageId, ...]
    _closed_sections: frozenset[SettingsPageId]
    _nav: tuple[SettingsNavItem, ...]
    _tabs: tuple[SettingsNavItem, ...]
    _links: tuple[SettingsNavItem, ...]
    _section_crumb: SettingsCrumb | None
    _page_crumb: SettingsCrumb | None

    def _init_navigation(self) -> None:
        self._back = ()
        self._forward = ()
        self._closed_sections = frozenset()
        self._nav = ()
        self._tabs = ()
        self._links = ()
        self._section_crumb = None
        self._page_crumb = None

    @property
    def nav(self) -> tuple[SettingsNavItem, ...]:
        """The tree's rows (window): the pages the search left, under open sections."""
        return self._nav

    @property
    def tabs(self) -> tuple[SettingsNavItem, ...]:
        """The pages as tabs (card): the ones the search left, sections aside."""
        return self._tabs

    @property
    def links(self) -> tuple[SettingsNavItem, ...]:
        """A section's page: links to the pages under it that the search left."""
        return self._links

    @property
    def section_crumb(self) -> SettingsCrumb | None:
        """The breadcrumb of the section above the page (None at the top level)."""
        return self._section_crumb

    @property
    def page_crumb(self) -> SettingsCrumb | None:
        return self._page_crumb

    @property
    def has_section_crumb(self) -> bool:
        return self._section_crumb is not None

    @property
    def can_go_back(self) -> bool:
        return len(self._back) > 0

    @property
    def can_go_forward(self) -> bool:
        return len(self._forward) > 0

    @property
    def is_group_page(self) -> bool:
        node = settings_tree.find(self._nodes, self._selected_page)
        return self._is_shown(node is not None and node.is_group)

    @property
    def is_language_page(self) -> bool:
        return self._is_page(SettingsPageId.LANGUAGE)

    @property
    def is_tiles_page(self) -> bool:
        return self._is_page(SettingsPageId.TILES)

    @property
    def is_system_page(self) -> bool:
        return self._is_page(SettingsPageId.SYSTEM)

    @property
    def is_subscriptions_page(self) -> bool:
        return self._is_page(SettingsPageId.SUBSCRIPTIONS)

    @property
    def is_versions_page(self) -> bool:
        return self._is_page(SettingsPageId.VERSIONS)

    @property
    def is_configurations_page(self) -> bool:
        return self._is_page(SettingsPageId.CONFIGURATIONS)

    @property
    def is_memory_page(self) -> bool:
        return self._is_page(SettingsPageId.MEMORY)

    @property
    def is_toolkit_page(self) -> bool:
        return self._is_page(SettingsPageId.TOOLKIT)

    @property
    def is_telemetry_page(self) -> bool:
        return self._is_page(SettingsPageId.TELEMETRY)

    @property
    def is_mcp_page(self) -> bool:
        return self._is_page(SettingsPageId.MCP)

    @property
    def is_machines_page(self) -> bool:
        return self._is_page(SettingsPageId.MACHINES)

    @property
    def is_method_page(self) -> bool:
        return self._is_page(SettingsPageId.METHOD)

    @property
    def is_folders_page(self) -> bool:
        return self._is_page(SettingsPageId.FOLDERS)

    @property
    def is_terminal_page(self) -> bool:
        return self._is_page(SettingsPageId.TERMINAL)

    @property
    def is_terminal_app_page(self) -> bool:
        return self._is_page(SettingsPageId.TERMINAL_APP)

    @property
    def is_history_page(self) -> bool:
        return self._is_page(SettingsPageId.HISTORY)

    @property
    def is_shortcuts_page(self) -> bool:
        return self._is_page(SettingsPageId.SHORTCUTS)

    def select_page(self, page: SettingsPageId) -> None:
        """A tap on a row, a tab, a link or a breadcrumb: the page shows, and its sections open."""
        self._select_page(page)

    def toggle_section(self, section: SettingsPageId) -> None:
        """Opens or closes a section of the tree."""
        closed = self._closed_sections
        self._closed_sections = closed - {section} if section in closed else closed | {section}
        self._update_nav()

    def tap_chevron(self, page: SettingsPageId) -> None:
        """A tap on a tree row's chevron cell: a section opens or closes, a page is selected."""
        node = settings_tree.find(self._nodes, page)
        if node is not None and node.is_group:
            self.toggle_section(page)
        else:
            self.select_page(page)

    def go_back(self) -> None:
        if not self._back:
            return
        page = self._back[-1]
        self._back = self._back[:-1]
        self._forward = (self._selected_page, *self._forward)
        self._set_selected_page(page)
        self._raise_history()

    def go_forward(self) -> None:
        if not self._forward:
            return
        page = self._forward[0]
        self._forward = self._forward[1:]
        self._back = (*self._back, self._selected_page)
        self._set_selected_page(page)
        self._raise_history()

    def _is_page(self, page: SettingsPageId) -> bool:
        return self._is_shown(self._selected_page == page)

    def _is_shown(self, is_page: bool) -> bool:
        return self.has_results and is_page

    def _set_selected_page(self, page: SettingsPageId) -> None:
        if self._set("selected_page", page):
            self._raise_pages()
            self._update_nav()
            if page == SettingsPageId.VERSIONS:
                self._refresh_versions(False)
            if page == SettingsPageId.METHOD:
                self._refresh_launch_apps(True)
            if page == SettingsPageId.SUBSCRIPTIONS:
                self._refresh_browsers()
            if page == SettingsPageId.MEMORY:
                self._read_memory()
            if page == SettingsPageId.TOOLKIT:
                self._read_toolkit()

    def _select_page(self, page: SettingsPageId) -> None:
        above = settings_tree.ancestors(self._nodes, page)
        if any(section in self._closed_sections for section in above):
            self._closed_sections = self._closed_sections - set(above)
        self._navigate(page)
        self._update_nav()

    def _navigate(self, page: SettingsPageId) -> None:
        """Shows another page and remembers the one left for "back"; "forward" starts over."""
        if page == self._selected_page:
            return
        self._back = (*self._back, self._selected_page)
        self._forward = ()
        self._set_selected_page(page)
        self._raise_history()

    def _forget_history(self) -> None:
        self._back = ()
        self._forward = ()
        self._raise_history()

    def _raise_history(self) -> None:
        self.changed("can_go_back", "can_go_forward")

    def _raise_pages(self) -> None:
        self.changed("is_group_page", *(name for name, _ in _PAGE_FLAGS))

    def _update_nav(self) -> None:
        """Rebuilds the tree, the tabs, the links and the breadcrumbs from the search and the selection."""
        kept = set(self._match.pages)
        searching = self._searching
        nodes = [node for node in self._nodes if node.page in kept]
        self._set(
            "nav",
            tuple(
                self._item(node, searching or node.page not in self._closed_sections)
                for node in nodes
                if searching or not self._under_closed_section(node.page)
            ),
        )
        self._set("tabs", tuple(self._item(node, True) for node in nodes if not node.is_group))
        self._set("links", tuple(self._item(node, True) for node in nodes if node.parent == self._selected_page))
        path = settings_tree.path(self._nodes, self._selected_page)
        if self._set("section_crumb", self._crumb(path[-2]) if len(path) > 1 else None):
            self.changed("has_section_crumb")
        self._set("page_crumb", self._crumb(path[-1]) if path else None)

    def _under_closed_section(self, page: SettingsPageId) -> bool:
        return any(section in self._closed_sections for section in settings_tree.ancestors(self._nodes, page))

    def _crumb(self, page: SettingsPageId) -> SettingsCrumb:
        return SettingsCrumb(page=page, title=settings_search.title(self._t, page))

    def _item(self, node: SettingsNode, is_expanded: bool) -> SettingsNavItem:
        return SettingsNavItem(
            page=node.page,
            title=settings_search.title(self._t, node.page),
            depth=node.depth,
            is_group=node.is_group,
            is_expanded=is_expanded,
            is_selected=node.page == self._selected_page,
            has_mark=self._toolkit_marked
            and (node.page == SettingsPageId.TOOLKIT or (node.page == SettingsPageId.AGENTS and not is_expanded)),
        )
