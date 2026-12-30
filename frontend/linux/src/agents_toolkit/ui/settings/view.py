"""The settings, laid out like an IDE's (UI/Components/Settings/SettingsView.xaml, SettingsView.xaml.cs; the window's
part of SettingsPage.xaml.cs).

On the left a search box and the tree of sections and pages (a section's chevron opens or closes it; the selected row
is filled across), on the right the breadcrumbs of the selected page with back / forward over the page, OK / Cancel /
Apply at the bottom (choices wait in a draft until OK or Apply); a page's form opens in a sheet over the window
(sheet_frame.py). Only the page scrolls, in one scroller for every
page, so its position stays while lists in it are rebuilt. The search keeps the pages with a hit (and the sections
above them) and marks the hits. This is the window's layout (SettingsView.InWindow); the card shows the settings
itself. The controller puts the view in a PanelWindow and handles Esc: dismiss_popup(), then the view model's
cancel_editing(), then close().
"""

from __future__ import annotations

from gi.repository import Gtk

from agents_toolkit.design import icons
from agents_toolkit.presentation.settings.rows import SettingsNavItem
from agents_toolkit.presentation.settings.view_model import SettingsViewModel
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind, CardButton
from agents_toolkit.ui.settings.controls import Binder, TextField, clearable, enum_id, text_box
from agents_toolkit.ui.settings.layout import (
    CONTENT_PADDING,
    CONTROL_HEIGHT,
    CRUMB_SPACING,
    CRUMBS_MARGIN,
    FOOTER_BUTTON_SPACING,
    FOOTER_BUTTON_WIDTH,
    FOOTER_PADDING,
    NAV_PADDING,
    NAV_WIDTH,
    PAGE_PADDING,
    QUERY_MARGIN,
    TREE_CHEVRON_PADDING,
    TREE_INDENT,
    TREE_TITLE_PADDING,
    form_button,
    glyph,
    install_style,
    row,
    spaced,
    table_line,
)
from agents_toolkit.ui.settings.pages_configurations import ConfigurationsPage
from agents_toolkit.ui.settings.pages_general import (
    FoldersPage,
    GroupPage,
    HistoryPage,
    LanguagePage,
    SystemPage,
    TerminalAppPage,
    TerminalPage,
)
from agents_toolkit.ui.settings.pages_machines import MachinesPage
from agents_toolkit.ui.settings.pages_mcp import McpPage
from agents_toolkit.ui.settings.pages_memory import MemoryPage
from agents_toolkit.ui.settings.pages_method import MethodPage
from agents_toolkit.ui.settings.pages_shortcuts import ShortcutsPage
from agents_toolkit.ui.settings.pages_subscriptions import SubscriptionsPage
from agents_toolkit.ui.settings.pages_telemetry import TelemetryPage
from agents_toolkit.ui.settings.pages_tiles import TilesPage
from agents_toolkit.ui.settings.pages_toolkit import ToolkitPage
from agents_toolkit.ui.settings.pages_versions import VersionsPage
from agents_toolkit.ui.settings.sheet_bodies import body_for
from agents_toolkit.ui.settings.sheet_frame import SheetFrame
from agents_toolkit.ui.theme import Theme
from agents_toolkit.ui.widgets import fill, hbox, label, on_click, vbox

_PAGE_FLAGS = (
    "is_group_page",
    "is_language_page",
    "is_tiles_page",
    "is_system_page",
    "is_subscriptions_page",
    "is_versions_page",
    "is_configurations_page",
    "is_telemetry_page",
    "is_memory_page",
    "is_toolkit_page",
    "is_mcp_page",
    "is_machines_page",
    "is_method_page",
    "is_folders_page",
    "is_terminal_page",
    "is_terminal_app_page",
    "is_history_page",
    "is_shortcuts_page",
)


class SettingsView(Gtk.Box):
    def __init__(self, theme: Theme, model: SettingsViewModel) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        install_style()
        self._model = model
        self._binder = Binder()
        self._sheet_frame: SheetFrame | None = None
        self._sheet_binder: Binder | None = None
        body = hbox(0, self._build_nav(), _vertical_line(), self._build_content(theme))
        body.set_vexpand(True)
        self.append(body)
        self.append(table_line())
        self.append(self._build_footer())
        binder = self._binder
        binder.watch(model, "t", self._texts)
        binder.watch(model, "query", self._query_field.refresh)
        binder.watch(model, "has_no_results", lambda: self._nothing.set_visible(model.has_no_results))
        binder.watch(model, "nav", self._rebuild_nav)
        binder.watch(model, ("section_crumb", "has_section_crumb", "page_crumb", "has_results"), self._show_crumbs)
        binder.watch(model, ("can_go_back", "can_go_forward"), self._show_history)
        binder.watch(model, "can_apply", lambda: self._apply.set_sensitive(model.can_apply))
        binder.watch(model, "can_save", lambda: self._ok.set_sensitive(model.can_save))
        binder.watch(model, _PAGE_FLAGS, self._show_pages)
        binder.watch(model, "sheet", self._show_sheet)

    def focus_query(self) -> None:
        """Puts the caret in the search box, so typing searches right away."""
        self._query.grab_focus()

    def dismiss_popup(self) -> bool:
        """Closes a select's open list; True when one was open."""
        popover = _open_popover(self)
        if popover is None:
            return False
        popover.popdown()
        return True

    def release(self) -> None:
        """Lets go of the view model (its watchers): call it when the view is dropped while the view model lives on."""
        self._drop_sheet()
        self._binder.release()

    def _show_sheet(self) -> None:
        """The view model's sheet over the window (sheet_frame.py): a new one is presented, a gone one taken away."""
        sheet = self._model.sheet
        if self._sheet_frame is not None and self._sheet_frame.sheet is sheet:
            return
        self._drop_sheet()
        if sheet is None:
            return
        binder = Binder()
        frame = SheetFrame(sheet, body_for(sheet, self._model, binder), binder)
        self._sheet_binder = binder
        self._sheet_frame = frame
        frame.present(self)

    def _drop_sheet(self) -> None:
        frame, binder = self._sheet_frame, self._sheet_binder
        self._sheet_frame = None
        self._sheet_binder = None
        if frame is not None:
            frame.dismiss()
        if binder is not None:
            binder.release()

    # Building.

    def _build_nav(self) -> Gtk.Widget:
        """The search box over the tree (sections and pages, indented by depth, top-level titles strong)."""
        model = self._model
        self._query = spaced(clearable(text_box("settings-search")), QUERY_MARGIN)
        self._query_field = TextField(self._query, lambda: model.query, self._put_query)
        self._nothing = spaced(label("", "at-caption", "at-tertiary", wrap=True), QUERY_MARGIN)
        self._nothing.set_valign(Gtk.Align.START)
        self._nothing.set_max_width_chars(1)  # wraps at the tree's width instead of widening it
        self._tree = vbox(0)
        tree_scroll = Gtk.ScrolledWindow()
        self._tree_scroll = tree_scroll
        tree_scroll.set_policy(Gtk.PolicyType.NEVER, Gtk.PolicyType.AUTOMATIC)
        tree_scroll.set_child(self._tree)
        tree_scroll.set_vexpand(True)
        nav = spaced(vbox(0, self._query, self._nothing, tree_scroll), NAV_PADDING)
        nav.set_size_request(NAV_WIDTH, -1)
        nav.set_hexpand(False)
        return nav

    def _build_content(self, theme: Theme) -> Gtk.Widget:
        """The page under its breadcrumbs and back / forward; only the page scrolls."""
        model = self._model
        self._section_crumb = label("", "at-body", "at-strong", "at-secondary", name="settings-crumb-section")
        on_click(self._section_crumb, self._open_section)
        self._crumb_chevron = glyph(icons.CHEVRON_RIGHT)
        self._page_crumb = label("", "at-body", "at-strong", name="settings-crumb-page")
        self._crumbs = hbox(CRUMB_SPACING, self._section_crumb, self._crumb_chevron, self._page_crumb)
        self._crumbs.set_valign(Gtk.Align.CENTER)
        self._crumbs.set_hexpand(True)
        self._back = CardButton(ButtonKind.ICON, icon=icons.ARROW_LEFT, on_click=model.go_back)
        self._forward = CardButton(ButtonKind.ICON, icon=icons.ARROW_RIGHT, on_click=model.go_forward)
        for button in (self._back, self._forward):
            button.set_valign(Gtk.Align.CENTER)
        crumbs_bar = spaced(hbox(0, self._crumbs, self._back, self._forward), PAGE_PADDING)
        crumbs_bar.set_margin_bottom(CRUMBS_MARGIN[3])
        crumbs_bar.set_size_request(-1, CONTROL_HEIGHT)
        # Before the pages: a form already open when they are built is revealed in it.
        self._viewport = Gtk.Viewport()
        binder = self._binder
        self._pages: tuple[tuple[Gtk.Widget, str], ...] = (
            (GroupPage(model, binder), "is_group_page"),
            (LanguagePage(model, binder), "is_language_page"),
            (TilesPage(theme, model, binder), "is_tiles_page"),
            (SystemPage(model, binder), "is_system_page"),
            (SubscriptionsPage(model, binder), "is_subscriptions_page"),
            (VersionsPage(model, binder), "is_versions_page"),
            (ConfigurationsPage(model, binder), "is_configurations_page"),
            (TelemetryPage(model, binder), "is_telemetry_page"),
            (MemoryPage(model.memory, binder), "is_memory_page"),
            (ToolkitPage(model.toolkit, binder), "is_toolkit_page"),
            (McpPage(model, binder), "is_mcp_page"),
            (MachinesPage(theme, model.machines, binder), "is_machines_page"),
            (MethodPage(model, binder), "is_method_page"),
            (FoldersPage(model, binder), "is_folders_page"),
            (TerminalPage(model, binder), "is_terminal_page"),
            (TerminalAppPage(model, binder), "is_terminal_app_page"),
            (HistoryPage(model, binder), "is_history_page"),
            (ShortcutsPage(model, binder), "is_shortcuts_page"),
        )
        pages = spaced(vbox(0, *(page for page, _ in self._pages)), PAGE_PADDING)
        self._viewport.set_child(pages)
        page_scroll = Gtk.ScrolledWindow()
        self._page_scroll = page_scroll
        page_scroll.set_policy(Gtk.PolicyType.NEVER, Gtk.PolicyType.AUTOMATIC)
        page_scroll.set_child(self._viewport)
        page_scroll.set_vexpand(True)
        content = spaced(vbox(0, crumbs_bar, page_scroll), CONTENT_PADDING)
        content.set_hexpand(True)
        return content

    @property
    def hidden_height(self) -> float:
        """How much of the open page lies outside the window until it is scrolled: 0 by design (docs/design.md)."""
        return _hidden_height(self._page_scroll)

    @property
    def hidden_nav_height(self) -> float:
        """The same of the tree with its sections open."""
        return _hidden_height(self._tree_scroll)

    def _build_footer(self) -> Gtk.Widget:
        """OK / Cancel / Apply, like an IDE's: choices wait in the draft until OK or Apply; Cancel drops them."""
        model = self._model
        self._ok = form_button(ButtonKind.ACCENT, model.ok, "settings-ok", FOOTER_BUTTON_WIDTH)
        self._cancel = form_button(ButtonKind.STANDARD, model.close, "settings-cancel", FOOTER_BUTTON_WIDTH)
        self._apply = form_button(ButtonKind.STANDARD, model.apply_draft, "settings-apply", FOOTER_BUTTON_WIDTH)
        footer = spaced(hbox(FOOTER_BUTTON_SPACING, self._ok, self._cancel, self._apply), FOOTER_PADDING)
        footer.set_halign(Gtk.Align.END)
        return footer

    # Showing the view model.

    def _texts(self) -> None:
        t = self._model.t
        self._query.set_placeholder_text(t.settings_search)
        self._nothing.set_label(t.settings_nothing_found)
        self._back.set_tooltip_text(t.back)
        self._forward.set_tooltip_text(t.forward)
        self._ok.set_text(t.ok_button)
        self._cancel.set_text(t.cancel)
        self._apply.set_text(t.apply_button)

    def _put_query(self, text: str) -> None:
        self._model.query = text

    def _rebuild_nav(self) -> None:
        fill(self._tree, [self._nav_row(item) for item in self._model.nav])

    def _nav_row(self, item: SettingsNavItem) -> Gtk.Widget:
        """A tree row: the chevron cell (the indent is in it; opens or closes a section, selects a page), the title."""
        model = self._model
        page = item.page
        chevron = glyph(icons.CHEVRON_DOWN if item.is_expanded else icons.CHEVRON_RIGHT)
        chevron.set_opacity(1.0 if item.is_group else 0.0)
        chevron.set_margin_start(TREE_INDENT * item.depth)
        chevron_cell = spaced(hbox(0, chevron), TREE_CHEVRON_PADDING)
        on_click(chevron_cell, lambda: model.tap_chevron(page))
        title = label(item.title, "at-body", *(("at-strong",) if item.is_top_level else ()))
        title.set_max_width_chars(1)
        title.set_hexpand(True)
        # Something there waits for a choice (the shared toolkit's conflicts): a dot after the title.
        mark = label("●", "at-caution")
        mark.set_visible(item.has_mark)
        title_cell = spaced(hbox(0, title, mark), TREE_TITLE_PADDING)
        title_cell.set_hexpand(True)
        title_cell.set_name(f"settings-nav:{enum_id(page)}")
        on_click(title_cell, lambda: model.select_page(page))
        # The row's cells show the item (C#: the template's BindingContext): `model` Title, Depth, IsSelected….
        return tag_model(row([chevron_cell, title_cell], selected=item.is_selected), item)

    def _show_crumbs(self) -> None:
        """The section above the page in the secondary colour (a tap opens it), a chevron, the page: two places."""
        model = self._model
        section = model.section_crumb
        page = model.page_crumb
        self._crumbs.set_visible(model.has_results)
        self._section_crumb.set_label(section.title if section is not None else "")
        self._section_crumb.set_visible(model.has_section_crumb)
        self._crumb_chevron.set_visible(model.has_section_crumb)
        self._page_crumb.set_label(page.title if page is not None else "")

    def _open_section(self) -> None:
        section = self._model.section_crumb
        if section is not None:
            self._model.select_page(section.page)

    def _show_history(self) -> None:
        self._back.set_sensitive(self._model.can_go_back)
        self._forward.set_sensitive(self._model.can_go_forward)

    def _show_pages(self) -> None:
        model = self._model
        for page, flag in self._pages:
            page.set_visible(bool(getattr(model, flag)))


def _hidden_height(scroll: Gtk.ScrolledWindow) -> float:
    adjustment = scroll.get_vadjustment()
    return max(0.0, adjustment.get_upper() - adjustment.get_page_size())


def _vertical_line() -> Gtk.Widget:
    """The divider between the tree and the page."""
    line = table_line()
    line.set_vexpand(True)
    return line


def _open_popover(widget: Gtk.Widget) -> Gtk.Popover | None:
    """A select's list that is open under `widget` (a drop-down's popover is its child in the widget tree)."""
    child = widget.get_first_child()
    while child is not None:
        if isinstance(child, Gtk.Popover) and child.get_visible():
            return child
        found = _open_popover(child)
        if found is not None:
            return found
        child = child.get_next_sibling()
    return None
