"""Settings › Machines (the Windows client's Components/Machines/MachinesPage.xaml; MachinesViewModel;
docs/remote-agents/ui.md), like an IDE's table settings: the help, the machines table ("+ − ✎"; this computer first,
each server with its address and state, a double click renames a server), then the selected server's details
(connection with the problem worded, address, key, build; Update with its steps under it, Clean…; links to its
subscriptions and agents' CLIs), and its folders: a table ("+ −") and the selected mapping's details.
"""

from __future__ import annotations

from collections.abc import Callable

from gi.repository import Gtk, Pango

from agents_tray.design import icons
from agents_tray.presentation.machines.machines_view_model import MachinesViewModel
from agents_tray.presentation.machines.models import FolderRow, MachineRow
from agents_tray.presentation.settings.editors import RenameEditor
from agents_tray.protocol.models import is_local_machine
from agents_tray.ui.automation import tag_model
from agents_tray.ui.controls import ButtonKind, CardButton, Glyph
from agents_tray.ui.folders.details_view import FolderDetailsView
from agents_tray.ui.machines.form import unselect_on_blur
from agents_tray.ui.machines.run_steps import RunStepsView
from agents_tray.ui.machines.style import install_styles, show_level
from agents_tray.ui.settings.controls import (
    Binder,
    DoubleTap,
    TextField,
    focus_soon,
    on_activate,
    on_every_tap,
    text_box,
)
from agents_tray.ui.settings.layout import (
    EDITOR_MARGIN,
    FORM_BUTTON_SPACING,
    FORM_BUTTON_WIDTH,
    FORM_LABEL_SPACING,
    HELP_MARGIN,
    SECTION_MARGIN,
    TABLE_CELL_PADDING,
    TABLE_HELP_MARGIN,
    TABLE_LABEL_MARGIN,
    Header,
    caption,
    cell,
    cell_label,
    empty_note,
    form_button,
    row,
    spaced,
    table,
    table_line,
    toggle_class,
    toolbar,
)
from agents_tray.ui.theme import Theme
from agents_tray.ui.widgets import fill, hbox, label, vbox

ADDRESS_COLUMN = 190
STATE_COLUMN = 130
COPY_COLUMN = 220
_NAME_MAX_LENGTH = 40
_DETAIL_ROWS = 6


class MachinesPage(Gtk.Box):
    def __init__(self, theme: Theme, model: MachinesViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        install_styles()
        self._model = model
        self._taps = DoubleTap()
        self._row_binder = binder.child()
        self._renaming: str | None = None
        self._help = caption(HELP_MARGIN)
        self._table_label = spaced(label("", "at-body"), TABLE_LABEL_MARGIN)
        self._add = CardButton(ButtonKind.ICON, icon=icons.PLUS, on_click=model.add, name="machines-add")
        self._remove = CardButton(ButtonKind.ICON, icon=icons.MINUS, on_click=model.remove, name="machines-remove")
        self._rename = CardButton(ButtonKind.ICON, icon=icons.RENAME, on_click=model.rename, name="machines-rename")
        self._header = Header((None, ADDRESS_COLUMN, STATE_COLUMN))
        self._rows = vbox(0)
        self._rows.set_name("machines-rows")
        machines = table(
            toolbar(self._add, self._remove, self._rename), table_line(), self._header.widget, table_line(), self._rows
        )
        self._local_help = caption(TABLE_HELP_MARGIN)
        self._details = _ServerDetails(theme, model, binder)
        for child in (self._help, self._table_label, machines, self._local_help, self._details):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(model, "rows", self._rebuild)
        binder.watch(model, ("can_remove", "can_rename"), self._show_toolbar)
        binder.watch(model, ("is_local_selected", "is_server_selected"), self._show_selected)

    def _texts(self) -> None:
        t = self._model.t
        self._help.set_label(t.machines_help)
        self._table_label.set_label(t.machines_field)
        self._add.set_tooltip_text(t.add_machine)
        self._remove.set_tooltip_text(t.remove_machine)
        self._rename.set_tooltip_text(t.rename_machine)
        self._header.set_texts(t.column_name, t.column_address, t.column_state)
        self._local_help.set_label(t.this_computer_help)

    def _show_toolbar(self) -> None:
        self._remove.set_sensitive(self._model.can_remove)
        self._rename.set_sensitive(self._model.can_rename)

    def _show_selected(self) -> None:
        self._local_help.set_visible(self._model.is_local_selected)
        self._details.set_visible(self._model.is_server_selected)

    def _rebuild(self) -> None:
        self._row_binder.release()
        widgets: list[Gtk.Widget] = []
        renaming: str | None = None
        for item in self._model.rows:
            if item.is_editing and item.editor is not None:
                widgets.append(self._editing_row(item, item.editor))
                renaming = item.id
            else:
                widgets.append(self._row(item))
        fill(self._rows, widgets)
        self._renaming = renaming

    def _row(self, item: MachineRow) -> Gtk.Widget:
        model = self._model
        machine = item.id
        mark = Glyph(icons.WINDOW if is_local_machine(machine) else icons.SERVER)
        mark.add_css_class("at-glyph")
        name = cell_label()
        name.set_label(item.name)
        name.set_hexpand(True)
        name.set_tooltip_text(item.name)
        name_cell = cell(hbox(6, mark, name), None, "name")
        on_every_tap(name_cell, lambda: self._tap_name(machine))
        address = cell_label("at-secondary", ellipsize=Pango.EllipsizeMode.MIDDLE)
        address.set_label(item.address)
        state = cell_label()
        state.set_label(item.state)
        show_level(state, item.level)
        widget = row(
            [
                name_cell,
                cell(address, ADDRESS_COLUMN, "address", lambda: model.select(machine)),
                cell(state, STATE_COLUMN, "state", lambda: model.select(machine)),
            ],
            selected=item.is_selected,
            name=item.row_id,
        )
        return tag_model(widget, item)

    def _tap_name(self, machine: str) -> None:
        if self._taps.is_double(machine):
            self._model.start_rename(machine)
        else:
            self._model.select(machine)

    def _editing_row(self, item: MachineRow, editor: RenameEditor) -> Gtk.Widget:
        """Renamed: the name becomes a text box with Save and Cancel (Enter saves)."""
        t = self._model.t
        entry = text_box("machine-name", _NAME_MAX_LENGTH)

        def put(text: str) -> None:
            editor.name = text

        field = TextField(entry, lambda: editor.name, put)
        on_activate(entry, editor.save)
        save = form_button(ButtonKind.ACCENT, editor.save, "machine-name-save")
        save.set_text(t.save_button)
        cancel = form_button(ButtonKind.STANDARD, editor.cancel)
        cancel.set_text(t.cancel)
        error = caption(EDITOR_MARGIN, "at-critical", name="machine-name-error")

        def show_error() -> None:
            error.set_label(editor.error or "")
            error.set_visible(editor.has_error)

        self._row_binder.watch(editor, "name", field.refresh)
        self._row_binder.watch(editor, ("error", "has_error"), show_error)
        content = spaced(vbox(0, hbox(FORM_BUTTON_SPACING, entry, save, cancel), error), TABLE_CELL_PADDING)
        content.set_hexpand(True)
        widget = Gtk.Box()
        widget.append(content)
        widget.set_name(item.row_id)
        tag_model(widget, item)
        toggle_class(widget, "at-selected", item.is_selected)
        focus_soon(entry, select_all=self._renaming != item.id)
        return widget


class _ServerDetails(Gtk.Box):
    """The selected server: its facts, Update (its steps under it) and Clean…, the links, its folders."""

    def __init__(self, theme: Theme, model: MachinesViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self.set_name("machine-details")
        self._model = model
        self._facts = Gtk.Grid(column_spacing=FORM_LABEL_SPACING, row_spacing=4)
        spaced(self._facts, SECTION_MARGIN)
        self._labels = tuple(label("", "at-caption") for _ in range(_DETAIL_ROWS - 1))
        self._connection = label("", "at-body", name="machine-connection")
        self._problem = label("", "at-body", "at-caution", wrap=True, name="machine-problem")
        self._address = Gtk.Label(xalign=0.0, selectable=True)
        self._address.add_css_class("at-body")
        self._address.set_name("machine-address")
        unselect_on_blur(self._address)
        self._key = label("", "at-body", name="machine-key", ellipsize=Pango.EllipsizeMode.MIDDLE)
        self._build = label("", "at-body", name="machine-build")
        self._memory = label("", "at-body", wrap=True, name="machine-memory")
        values = (self._connection, self._problem, self._address, self._key, self._build, self._memory)
        for index, value in enumerate(values):
            value.set_hexpand(True)
            self._facts.attach(value, 1, index, 1, 1)
        for index, caption_label in zip((0, 2, 3, 4, 5), self._labels, strict=True):
            self._facts.attach(caption_label, 0, index, 1, 1)
        self._update_help = caption(EDITOR_MARGIN, "at-caution", name="machine-update-help")
        self._update = CardButton(ButtonKind.STANDARD, name="machine-update", on_click=model.update)
        self._update.set_size_request(FORM_BUTTON_WIDTH, -1)
        self._clean = CardButton(ButtonKind.STANDARD, name="machine-clean", on_click=model.clean)
        self._clean.set_size_request(FORM_BUTTON_WIDTH, -1)
        buttons = spaced(hbox(8, self._update, self._clean), EDITOR_MARGIN)
        self._clean_help = caption(TABLE_HELP_MARGIN)
        self._update_done = caption((0, 4, 0, 0), "at-success", name="machine-update-done")
        self._steps = RunStepsView(binder, model.update_run)
        self._update_box = spaced(vbox(0, self._update_done, self._steps), EDITOR_MARGIN)
        self._subscriptions = _link(model.show_subscriptions, "machine-subscriptions")
        self._installs = _link(model.show_installs, "machine-installs")
        self._folders = _Folders(theme, model, binder)
        for child in (
            self._facts,
            self._update_help,
            buttons,
            self._clean_help,
            self._update_box,
            self._subscriptions,
            self._installs,
            self._folders,
        ):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(
            model,
            ("connection_text", "problem_text", "has_problem", "address_text", "key_text", "build_text", "memory_text"),
            self._show_facts,
        )
        binder.watch(model, ("update_help", "has_update_help", "can_update", "can_clean"), self._show_update)
        binder.watch(model, ("shows_update", "update_done_text", "has_update_done"), self._show_run)
        binder.watch(model, ("subscriptions_link", "installs_link"), self._show_links)

    def _texts(self) -> None:
        t = self._model.t
        for caption_label, text in zip(
            self._labels,
            (
                t.machine_connection_field,
                t.machine_address_field,
                t.machine_key_field,
                t.machine_build_field,
                t.machine_memory_field,
            ),
            strict=True,
        ):
            caption_label.set_label(text)
        self._update.set_text(t.update_machine)
        self._clean.set_text(t.clean_machine)
        self._clean_help.set_label(t.clean_help)

    def _show_facts(self) -> None:
        model = self._model
        self._connection.set_label(model.connection_text)
        self._problem.set_label(model.problem_text or "")
        self._problem.set_visible(model.has_problem)
        self._address.set_label(model.address_text)
        self._key.set_label(model.key_text)
        self._key.set_tooltip_text(model.key_text)
        self._build.set_label(model.build_text)
        self._memory.set_label(model.memory_text)

    def _show_update(self) -> None:
        model = self._model
        self._update_help.set_label(model.update_help)
        self._update_help.set_visible(model.has_update_help)
        # Update stands out (the accent) while the server part needs it (WinUI's MachinesUi.UpdateKind).
        self._update.set_kind(ButtonKind.ACCENT if model.has_update_help else ButtonKind.STANDARD)
        self._update.set_sensitive(model.can_update)
        self._clean.set_sensitive(model.can_clean)

    def _show_run(self) -> None:
        model = self._model
        self._update_box.set_visible(model.shows_update)
        self._update_done.set_label(model.update_done_text)
        self._update_done.set_visible(model.has_update_done)

    def _show_links(self) -> None:
        self._subscriptions.set_text(self._model.subscriptions_link)
        self._installs.set_text(self._model.installs_link)


class _Folders(Gtk.Box):
    """The server's folders: the table ("+ −"), its help, the selected mapping's details."""

    def __init__(self, theme: Theme, model: MachinesViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        details = model.folder_details
        self._label = spaced(label("", "at-body"), TABLE_LABEL_MARGIN)
        self._add = CardButton(ButtonKind.ICON, icon=icons.PLUS, on_click=model.add_folder, name="folders-add")
        self._unmap = CardButton(ButtonKind.ICON, icon=icons.MINUS, on_click=details.unmap, name="folders-unmap")
        self._header = Header((None, COPY_COLUMN, STATE_COLUMN))
        self._header_line = table_line()
        self._rows = vbox(0)
        self._rows.set_name("folders-rows")
        self._empty = empty_note("folders-empty")
        folders = table(
            toolbar(self._add, self._unmap),
            table_line(),
            self._header.widget,
            self._header_line,
            self._rows,
            self._empty,
        )
        self._help = caption(TABLE_HELP_MARGIN)
        self._details = spaced(FolderDetailsView(theme, details, binder), EDITOR_MARGIN)
        for child in (self._label, folders, self._help, self._details):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(model, "can_map_folder", lambda: self._add.set_sensitive(model.can_map_folder))
        binder.watch(details, "has_folder", lambda: self._unmap.set_sensitive(details.has_folder))
        binder.watch(model, ("folder_rows", "has_no_folders"), self._rebuild)

    def _texts(self) -> None:
        t = self._model.t
        self._label.set_label(t.machine_folders_field)
        self._add.set_tooltip_text(t.add_folder_mapping)
        self._unmap.set_tooltip_text(t.unmap_folder)
        self._header.set_texts(t.column_local_folder, t.column_server_folder, t.column_state)
        self._empty.set_label(t.no_folders)
        self._help.set_label(t.machine_folders_help)

    def _rebuild(self) -> None:
        model = self._model
        shown = not model.has_no_folders
        self._header.widget.set_visible(shown)
        self._header_line.set_visible(shown)
        self._empty.set_visible(model.has_no_folders)
        fill(self._rows, [self._row(item) for item in model.folder_rows])

    def _row(self, item: FolderRow) -> Gtk.Widget:
        model = self._model
        folder = item.local_folder
        local = cell_label(ellipsize=Pango.EllipsizeMode.MIDDLE)
        local.set_label(item.local_folder)
        local.set_tooltip_text(item.local_folder)
        copy = cell_label("at-secondary", ellipsize=Pango.EllipsizeMode.MIDDLE)
        copy.set_label(item.server_folder)
        copy.set_tooltip_text(item.server_folder)
        state = cell_label()
        state.set_label(item.state)
        state.set_tooltip_text(item.state)
        show_level(state, item.level)
        widget = row(
            [
                cell(local, None, None, lambda: model.select_folder(folder)),
                cell(copy, COPY_COLUMN, None, lambda: model.select_folder(folder)),
                cell(state, STATE_COLUMN, None, lambda: model.select_folder(folder)),
            ],
            selected=item.is_selected,
            name=item.row_id,
        )
        return tag_model(widget, item)


def _link(action: Callable[[], None], name: str) -> CardButton:
    """A link to another page (a text button)."""
    button = CardButton(ButtonKind.TEXT, name=name, on_click=action)
    button.set_halign(Gtk.Align.START)
    return button
