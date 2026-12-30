"""The settings' smaller pages (UI/Components/Settings/SettingsView.xaml): a section's links, Language, System settings,
Folders, Terminal (Windows), Terminal app (Linux) and Session history.

Each page is a box the view shows while the view model says it is the selected page; it binds its controls to the
view model through the view's Binder and calls the view model's methods.
"""

from __future__ import annotations

from gi.repository import Gtk, Pango

from agents_toolkit.presentation.settings.rows import HistoryFolderRow, LaunchFolderRow, SettingsNavItem
from agents_toolkit.presentation.settings.view_model import SettingsViewModel
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind, CardButton
from agents_toolkit.ui.settings.controls import Binder, Check, OptionRow, RadioGroup, Select, TextField, check_button
from agents_toolkit.ui.settings.controls import text_box as new_text_box
from agents_toolkit.ui.settings.layout import (
    HELP_MARGIN,
    LINK_SPACING,
    SELECT_WIDTH,
    SHOWN_COLUMN,
    TABLE_HELP_MARGIN,
    Header,
    caption,
    cell,
    cell_label,
    empty_note,
    field_row,
    match_caption,
    row,
    section_title,
    set_match,
    table,
    table_line,
    toolbar,
)
from agents_toolkit.ui.widgets import fill, hbox, label

_TERMINAL_APP_MAX_LENGTH = 260
_LAST_USED_COLUMN = 140
_FOLDER_BUTTON_SPACING = 8


class GroupPage(Gtk.Box):
    """A section's page: links to the pages under it that the search left."""

    def __init__(self, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL, spacing=LINK_SPACING)
        self._model = model
        binder.watch(model, "links", self._rebuild)

    def _rebuild(self) -> None:
        fill(self, [self._link(item) for item in self._model.links])

    def _link(self, item: SettingsNavItem) -> Gtk.Widget:
        page = item.page
        link = CardButton(ButtonKind.TEXT, text=item.title, on_click=lambda: self._model.select_page(page))
        link.set_halign(Gtk.Align.START)
        return link


class LanguagePage(Gtk.Box):
    """Language: a select, the languages named in themselves."""

    def __init__(self, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._field = label("", "at-body")
        self._select = Select(
            lambda: model.language_options,
            lambda: model.selected_language,
            model.choose_language,
            name="settings-language",
            width=SELECT_WIDTH,
        )
        self.append(field_row(self._field, self._select.widget))
        binder.watch(model, "t", lambda: self._field.set_label(model.t.language_field))
        binder.watch(model, ("language_options", "selected_language"), self._select.refresh)
        binder.watch(model, "highlight", lambda: self._select.set_match(model.highlight.language))


class SystemPage(Gtk.Box):
    """System settings: the data folder and a button that opens it."""

    def __init__(self, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._title = section_title()
        self._help = caption(HELP_MARGIN)
        self._folder = label("", "at-body", ellipsize=Pango.EllipsizeMode.MIDDLE)
        self._folder.set_hexpand(True)
        self._open = CardButton(ButtonKind.STANDARD, on_click=model.open_data_folder)
        self.append(self._title)
        self.append(self._help)
        self.append(hbox(_FOLDER_BUTTON_SPACING, self._folder, self._open))
        binder.watch(model, "t", self._texts)
        binder.watch(model, "data_folder", lambda: self._folder.set_label(model.data_folder))
        binder.watch(model, "highlight", lambda: set_match(self._title, model.highlight.data_folder))

    def _texts(self) -> None:
        t = self._model.t
        self._title.set_label(t.data_folder)
        self._help.set_label(t.data_folder_help)
        self._open.set_text(t.open_button)


class FoldersPage(Gtk.Box):
    """Folders: where agents start, the last used folder or always one folder (with "Choose…" beside it, not in the
    row: a tap on it must not also pin the current folder); under it the folders "New agent in" knows, in a table that
    shows or hides each (the default one always shown), searched and sorted by a header's click."""

    def __init__(self, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._title = section_title()
        self._last = OptionRow("folders-last")
        self._pinned = OptionRow("folders-pinned")
        self._pinned.button.set_hexpand(True)
        self._choose = CardButton(ButtonKind.STANDARD, on_click=model.choose_folder, name="folders-choose")
        self._choose.set_valign(Gtk.Align.CENTER)
        group = RadioGroup()
        Check(self._last.button, lambda: model.folder_last_used, model.use_last_folder, group)
        Check(self._pinned.button, lambda: model.folder_pinned, model.pin_folder, group)
        self.append(self._title)
        self.append(self._last.button)
        self.append(hbox(_FOLDER_BUTTON_SPACING, self._pinned.button, self._choose))
        self._build_launch_folders(binder)
        binder.watch(model, ("t", "last_folder_text", "pinned_folder_text"), self._texts)
        binder.watch(model, ("folder_pinned", "folder_last_used"), group.refresh)
        binder.watch(model, "highlight", self._marks)

    def _build_launch_folders(self, binder: Binder) -> None:
        model = self._model
        self._folders_title = section_title()
        self._search = new_text_box("folders-search")
        search = TextField(self._search, lambda: model.launch_folder_filter, model.set_launch_folder_filter)
        binder.watch(model, "launch_folder_filter", search.refresh)
        self._folder_header = cell_label("at-caption")
        self._use_header = cell_label("at-caption")
        for caption_label in (self._folder_header, self._use_header):
            caption_label.remove_css_class("at-body")
        self._header = hbox(
            0,
            cell(Gtk.Box(), SHOWN_COLUMN),
            cell(self._folder_header, name="folders-sort-folder", on_tap=model.sort_launch_folders_by_folder),
            cell(
                self._use_header, _LAST_USED_COLUMN, name="folders-sort-used", on_tap=model.sort_launch_folders_by_use
            ),
        )
        self._header_line = table_line()
        self._folder_rows = Gtk.Box(orientation=Gtk.Orientation.VERTICAL)
        self._no_match = empty_note()
        self._folders_help = match_caption(TABLE_HELP_MARGIN)
        self.append(self._folders_title)
        self.append(
            table(
                toolbar(self._search),
                table_line(),
                self._header,
                self._header_line,
                self._folder_rows,
                self._no_match,
            )
        )
        self.append(self._folders_help)
        binder.watch(model, "launch_folder_rows", self._rebuild_launch_folders)
        binder.watch(model, ("has_launch_folder_rows", "has_no_launch_folder_match"), self._show_launch_folders)
        binder.watch(model, ("folder_column_text", "use_column_text"), self._headers)

    def _marks(self) -> None:
        on = self._model.highlight.default_folder
        set_match(self._title, on)
        set_match(self._folders_title, on)
        set_match(self._folders_help, on)

    def _headers(self) -> None:
        self._folder_header.set_label(self._model.folder_column_text)
        self._use_header.set_label(self._model.use_column_text)

    def _show_launch_folders(self) -> None:
        model = self._model
        self._header.set_visible(model.has_launch_folder_rows)
        self._header_line.set_visible(model.has_launch_folder_rows)
        self._no_match.set_visible(model.has_no_launch_folder_match)

    def _rebuild_launch_folders(self) -> None:
        fill(self._folder_rows, [self._launch_folder_row(item) for item in self._model.launch_folder_rows])

    def _launch_folder_row(self, item: LaunchFolderRow) -> Gtk.Widget:
        model = self._model
        folder = item.folder
        shown = check_button("shown")
        Check(shown, lambda: item.is_shown, lambda: model.toggle_launch_folder(folder))
        shown.set_sensitive(item.can_hide)
        text = cell_label(ellipsize=Pango.EllipsizeMode.MIDDLE)
        text.set_label(folder)
        if item.is_default:
            text.add_css_class("at-strong")
        if not item.is_shown:
            text.add_css_class("at-tertiary")
        used = cell_label("at-caption")
        used.remove_css_class("at-body")
        used.set_label(item.last_used_text)
        widget = row(
            [cell(shown, SHOWN_COLUMN), cell(text), cell(used, _LAST_USED_COLUMN)],
            name=f"launch-folder:{folder}",
            tooltip=folder,
        )
        return tag_model(widget, item)

    def _texts(self) -> None:
        model = self._model
        t = model.t
        self._title.set_label(t.default_folder_menu)
        self._last.show(t.last_used_folder, model.last_folder_text)
        self._pinned.show(t.always_folder, model.pinned_folder_text)
        self._choose.set_text(t.choose_folder)
        self._folders_title.set_label(t.launch_folders_title)
        self._search.set_placeholder_text(t.search_folders)
        self._no_match.set_label(t.no_folder_matches)
        self._folders_help.set_label(t.launch_folders_help)
        self._headers()


class TerminalPage(Gtk.Box):
    """Terminal (Windows): agents start in a new window or a tab of the last one."""

    def __init__(self, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._title = section_title()
        self._help = caption(HELP_MARGIN)
        self._window = OptionRow()
        self._tab = OptionRow()
        group = RadioGroup()
        Check(self._window.button, lambda: model.terminal_new_window, model.new_window, group)
        Check(self._tab.button, lambda: model.terminal_new_tab, model.new_tab, group)
        for child in (self._title, self._help, self._window.button, self._tab.button):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(model, ("terminal_new_window", "terminal_new_tab"), group.refresh)
        binder.watch(model, "highlight", lambda: set_match(self._title, model.highlight.terminal))

    def _texts(self) -> None:
        t = self._model.t
        self._title.set_label(t.windows_terminal)
        self._help.set_label(t.terminal_help)
        self._window.show(t.terminal_new_window)
        self._tab.show(t.terminal_new_tab)


class TerminalAppPage(Gtk.Box):
    """Terminal (Linux): the emulator agents start in; left empty, the hint names the one picked."""

    def __init__(self, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._title = section_title()
        self._help = caption(HELP_MARGIN)
        self._entry = new_text_box(max_length=_TERMINAL_APP_MAX_LENGTH)
        field = TextField(self._entry, lambda: model.terminal_app_text, self._put)
        for child in (self._title, self._help, self._entry):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(model, "terminal_app_text", field.refresh)
        binder.watch(model, ("terminal_app_hint", "is_terminal_app_page"), self._hint)
        binder.watch(model, "highlight", lambda: set_match(self._title, model.highlight.terminal_app))

    def _texts(self) -> None:
        t = self._model.t
        self._title.set_label(t.terminal_app_field)
        self._help.set_label(t.terminal_app_help)

    def _put(self, text: str) -> None:
        self._model.terminal_app_text = text

    def _hint(self) -> None:
        # Read only on the page: reading it asks the backend once which terminal an empty field picks.
        if self._model.is_terminal_app_page:
            self._entry.set_placeholder_text(self._model.terminal_app_hint)


class HistoryPage(Gtk.Box):
    """Session history: the project folders, each with a check box to pin its tab (right after "All") and one to show
    it (unticked, it leaves the history with its sessions)."""

    def __init__(self, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._title = section_title()
        self._add = CardButton(ButtonKind.TEXT, on_click=model.add_history_folder)
        self._header = Header((SHOWN_COLUMN, SHOWN_COLUMN, None))
        self._header_line = table_line()
        self._rows = Gtk.Box(orientation=Gtk.Orientation.VERTICAL)
        self._empty = empty_note()
        self._help = match_caption(TABLE_HELP_MARGIN)
        self.append(self._title)
        self.append(
            table(toolbar(self._add), table_line(), self._header.widget, self._header_line, self._rows, self._empty)
        )
        self.append(self._help)
        binder.watch(model, "t", self._texts)
        binder.watch(model, "history_rows", self._rebuild)
        binder.watch(model, ("has_history_rows", "has_no_history_rows"), self._show_state)
        binder.watch(model, "highlight", self._marks)

    def _texts(self) -> None:
        t = self._model.t
        self._title.set_label(t.history_folders_title)
        self._add.set_text(t.add_history_folder)
        self._header.set_texts(t.column_pinned, t.column_shown, t.column_folder)
        self._empty.set_label(t.nothing_to_show)
        self._help.set_label(t.history_folders_help)

    def _show_state(self) -> None:
        model = self._model
        self._header.widget.set_visible(model.has_history_rows)
        self._header_line.set_visible(model.has_history_rows)
        self._empty.set_visible(model.has_no_history_rows)

    def _marks(self) -> None:
        on = self._model.highlight.history_folders
        set_match(self._title, on)
        set_match(self._help, on)

    def _rebuild(self) -> None:
        fill(self._rows, [self._row(item) for item in self._model.history_rows])

    def _row(self, item: HistoryFolderRow) -> Gtk.Widget:
        model = self._model
        folder = item.folder
        pinned = check_button("pinned")
        Check(pinned, lambda: item.is_pinned, lambda: model.toggle_folder_pin(folder))
        shown = check_button("shown")
        Check(shown, lambda: item.is_shown, lambda: model.toggle_folder_shown(folder))
        text = cell_label(ellipsize=Pango.EllipsizeMode.MIDDLE)
        text.set_label(folder)
        if not item.is_shown:
            text.add_css_class("at-tertiary")
        widget = row(
            [cell(pinned, SHOWN_COLUMN), cell(shown, SHOWN_COLUMN), cell(text)],
            name=f"history-folder:{folder}",
            tooltip=folder,
        )
        return tag_model(widget, item)
