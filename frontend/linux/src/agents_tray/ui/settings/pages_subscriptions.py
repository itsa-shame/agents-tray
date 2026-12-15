"""The agents page, like an IDE's table settings (UI/Components/Settings/SettingsView.xaml, Subscriptions; the reveal
of a form from SettingsView.xaml.cs).

The agent type select, then the table of its subscriptions or login (toolbar "+ − ✎", column headers, rows with the
default's radio; a click selects a row, a double click renames it: the name becomes a text box with Save and Cancel,
Enter saves; the master is marked after its name), the master's buttons (Make master, Take from / Give to master), the
help, and the form under the table: a new subscription's with a folder (name, what its folder copies from the master;
Claude's leads to its setup-token form), the setup token's (name, token), or the sync with the master (sync_form.py).
A form that opens is scrolled into sight, only when it opens: the view model raises its flags on every refresh.
"""

from __future__ import annotations

from collections.abc import Callable

from gi.repository import Gtk

from agents_tray.design import icons
from agents_tray.presentation.settings.editors import AddFolderEditor, AddSubscriptionEditor, RenameEditor, SeedChoice
from agents_tray.presentation.settings.rows import SubscriptionRow
from agents_tray.presentation.settings.view_model import SettingsViewModel
from agents_tray.presentation.texts import Texts
from agents_tray.ui.automation import tag_model
from agents_tray.ui.controls import ButtonKind, CardButton
from agents_tray.ui.settings.controls import (
    Binder,
    Check,
    DoubleTap,
    RadioGroup,
    Select,
    TextField,
    check_button,
    focus_soon,
    on_activate,
    on_every_tap,
    text_box,
)
from agents_tray.ui.settings.layout import (
    DEFAULT_COLUMN,
    EDITOR_MARGIN,
    FIELD_LABEL_MARGIN,
    FORM_BUTTON_SPACING,
    FORM_BUTTONS_MARGIN,
    PLAN_COLUMN,
    SELECT_WIDTH,
    TABLE_CELL_PADDING,
    TABLE_HELP_MARGIN,
    TABLE_LABEL_MARGIN,
    Header,
    caption,
    cell,
    cell_label,
    empty_note,
    field_row,
    form_button,
    match_label,
    row,
    set_match,
    spaced,
    table,
    table_line,
    toggle_class,
    toolbar,
    tree_form,
)
from agents_tray.ui.settings.machine_select import MachineSelect
from agents_tray.ui.settings.sync_form import SyncForm
from agents_tray.ui.widgets import fill, hbox, label, vbox

_NAME_MAX_LENGTH = 32

type Reveal = Callable[[Gtk.Widget], None]
"""ScrollReveal.Reveal: scrolls a widget of the page into sight once it is laid out."""


class SubscriptionsPage(Gtk.Box):
    def __init__(self, model: SettingsViewModel, binder: Binder, reveal: Reveal) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._reveal = reveal
        self._taps = DoubleTap()
        self._row_binder = binder.child()
        self._renaming: str | None = None
        self._claude_shown = False
        self._folder_shown = False
        self._sync_shown = False
        self._machine = MachineSelect(
            "subscriptions",
            lambda: model.machine_options,
            lambda: model.selected_subscriptions_machine,
            model.choose_subscriptions_machine,
        )
        self._agent_field = label("", "at-body")
        self._agent = Select(
            lambda: model.agent_type_options,
            lambda: model.selected_agent_type,
            model.choose_agent_type,
            name="subscriptions-agent",
            width=SELECT_WIDTH,
        )
        self._table_label = spaced(match_label("at-body"), TABLE_LABEL_MARGIN)
        self._add = CardButton(ButtonKind.ICON, icon=icons.PLUS, on_click=model.add_row, name="subscriptions-add")
        self._remove = CardButton(
            ButtonKind.ICON, icon=icons.MINUS, on_click=model.remove_row, name="subscriptions-remove"
        )
        self._rename = CardButton(
            ButtonKind.ICON, icon=icons.RENAME, on_click=model.rename_row, name="subscriptions-rename"
        )
        self._make_master = CardButton(ButtonKind.TEXT, on_click=model.make_master, name="subscriptions-make-master")
        self._take = CardButton(ButtonKind.TEXT, on_click=model.take_from_master, name="subscriptions-take-from-master")
        self._give = CardButton(ButtonKind.TEXT, on_click=model.give_to_master, name="subscriptions-give-to-master")
        self._error = caption(EDITOR_MARGIN, "at-critical", name="subscriptions-error")
        self._header = Header((DEFAULT_COLUMN, None, PLAN_COLUMN))
        self._header_line = table_line()
        self._rows = vbox(0)
        self._rows.set_name("subscriptions-rows")
        self._empty = empty_note("subscriptions-empty")
        self._help = caption(TABLE_HELP_MARGIN, name="subscriptions-help")
        self._claude = _ClaudeForm(model.add, binder)
        self._folder = _FolderForm(model.add_folder, binder)
        self._sync = SyncForm(model.sync, binder)
        subscriptions = table(
            toolbar(self._add, self._remove, self._rename, self._make_master, self._take, self._give),
            table_line(),
            self._header.widget,
            self._header_line,
            self._rows,
            self._empty,
        )
        for child in (
            self._machine.widget,
            field_row(self._agent_field, self._agent.widget),
            self._table_label,
            subscriptions,
            self._error,
            self._help,
            self._sync.widget,
            self._claude.widget,
            self._folder.widget,
        ):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(model, ("machine_options", "selected_subscriptions_machine"), self._machine.refresh)
        binder.watch(
            model,
            ("has_servers", "subscriptions_machine_note", "has_subscriptions_machine_note"),
            lambda: self._machine.show(model.has_servers, model.subscriptions_machine_note),
        )
        binder.watch(model, ("agent_type_options", "selected_agent_type"), self._agent.refresh)
        binder.watch(model, "rows", self._rebuild)
        binder.watch(
            model,
            ("has_rows", "has_no_rows", "empty_text", "can_add_row", "add_tip", "can_remove_row", "can_rename_row"),
            self._show_state,
        )
        binder.watch(model, ("show_add_form", "show_folder_add_form", "show_sync_form"), self._show_forms)
        binder.watch(model, ("can_make_master", "can_sync"), self._show_master)
        binder.watch(
            model,
            ("subscriptions_error", "has_subscriptions_error"),
            lambda: self._show_error(model.subscriptions_error),
        )
        binder.watch(model, "highlight", lambda: set_match(self._table_label, model.highlight.subscriptions))

    def _texts(self) -> None:
        t = self._model.t
        self._machine.set_texts(t.machine_select_field)
        self._agent_field.set_label(t.agent_field)
        self._table_label.set_label(t.subscriptions_field)
        self._remove.set_tooltip_text(t.remove_account)
        self._rename.set_tooltip_text(t.rename_account)
        self._header.set_texts(t.column_default, t.column_name, t.column_plan)
        self._help.set_label(t.subscriptions_help)
        self._make_master.set_text(t.make_master)
        self._take.set_text(t.take_from_master)
        self._give.set_text(t.give_to_master)
        self._claude.set_texts(t)
        self._folder.set_texts(t)
        self._sync.set_texts(t)

    def _show_master(self) -> None:
        self._make_master.set_sensitive(self._model.can_make_master)
        self._take.set_sensitive(self._model.can_sync)
        self._give.set_sensitive(self._model.can_sync)

    def _show_error(self, error: str | None) -> None:
        self._error.set_label(error or "")
        self._error.set_visible(error is not None)

    def _show_state(self) -> None:
        model = self._model
        self._header.widget.set_visible(model.has_rows)
        self._header_line.set_visible(model.has_rows)
        self._empty.set_label(model.empty_text)
        self._empty.set_visible(model.has_no_rows)
        self._add.set_sensitive(model.can_add_row)
        self._add.set_tooltip_text(model.add_tip)
        self._remove.set_sensitive(model.can_remove_row)
        self._rename.set_sensitive(model.can_rename_row)

    def _show_forms(self) -> None:
        claude = self._model.show_add_form
        folder = self._model.show_folder_add_form
        sync = self._model.show_sync_form
        self._claude.widget.set_visible(claude)
        self._folder.widget.set_visible(folder)
        self._sync.widget.set_visible(sync)
        if claude and not self._claude_shown:
            self._reveal(self._claude.widget)
            focus_soon(self._claude.name)
        if folder and not self._folder_shown:
            self._reveal(self._folder.widget)
            focus_soon(self._folder.name)
        if sync and not self._sync_shown:
            self._reveal(self._sync.widget)
        self._claude_shown = claude
        self._folder_shown = folder
        self._sync_shown = sync

    def _rebuild(self) -> None:
        self._row_binder.release()
        group = RadioGroup()
        widgets: list[Gtk.Widget] = []
        renaming: str | None = None
        for item in self._model.rows:
            if item.is_editing and item.editor is not None:
                widgets.append(self._editing_row(item, item.editor))
                renaming = item.id
            else:
                widgets.append(self._row(item, group))
        fill(self._rows, widgets)
        self._renaming = renaming

    def _row(self, item: SubscriptionRow, group: RadioGroup) -> Gtk.Widget:
        model = self._model
        account = item.id
        radio = check_button("default")
        Check(radio, lambda: item.is_default, lambda: model.choose_default(account), group)
        name = match_label("at-body")
        name.set_label(item.name)
        set_match(name, item.is_match)
        plan = cell_label("at-secondary")
        plan.set_label(item.plan)
        name_box = hbox(FORM_BUTTON_SPACING, name)
        if item.is_master:
            name_box.append(label(item.master_text, "at-caption", name="master"))
        name_cell = cell(name_box, None, "name")
        on_every_tap(name_cell, lambda: self._tap_name(account))
        widget = row(
            [
                cell(radio, DEFAULT_COLUMN),
                name_cell,
                cell(plan, PLAN_COLUMN, "plan", lambda: model.select_row(account)),
            ],
            selected=item.is_selected,
            name=f"subscription:{account}",
        )
        return tag_model(widget, item)

    def _tap_name(self, account: str) -> None:
        if self._taps.is_double(account):
            self._model.start_rename(account)
        else:
            self._model.select_row(account)

    def _editing_row(self, item: SubscriptionRow, editor: RenameEditor) -> Gtk.Widget:
        """Renamed: the name becomes a text box with Save and Cancel; the caret goes in (all selected when it opens)."""
        t = item.t
        entry = text_box(max_length=_NAME_MAX_LENGTH)

        def put(text: str) -> None:
            editor.name = text

        field = TextField(entry, lambda: editor.name, put)
        on_activate(entry, editor.save)
        save = form_button(ButtonKind.ACCENT, editor.save)
        save.set_text(t.save_button)
        cancel = form_button(ButtonKind.STANDARD, editor.cancel)
        cancel.set_text(t.cancel)
        error = caption(EDITOR_MARGIN, "at-critical")

        def show_error() -> None:
            error.set_label(editor.error or "")
            error.set_visible(editor.has_error)

        self._row_binder.watch(editor, "name", field.refresh)
        self._row_binder.watch(editor, ("error", "has_error"), show_error)
        content = spaced(vbox(0, hbox(FORM_BUTTON_SPACING, entry, save, cancel), error), TABLE_CELL_PADDING)
        content.set_hexpand(True)
        widget = Gtk.Box()
        widget.append(content)
        widget.set_name(f"subscription:{item.id}")
        tag_model(widget, item)
        toggle_class(widget, "at-selected", item.is_selected)
        focus_soon(entry, select_all=self._renaming != item.id)
        return widget


class _ClaudeForm:
    """A new Claude subscription: name and setup token."""

    def __init__(self, editor: AddSubscriptionEditor, binder: Binder) -> None:
        self._editor = editor
        self._title = label("", "at-body", "at-strong")
        self._help = caption(EDITOR_MARGIN)
        self._name_label = spaced(label("", "at-body"), FIELD_LABEL_MARGIN)
        self.name = text_box("claude-form-name", _NAME_MAX_LENGTH)
        self._token_label = label("", "at-body")
        self._token_label.set_hexpand(True)
        self._get_token = CardButton(ButtonKind.TEXT, on_click=editor.get_token, name="claude-form-get-token")
        self._token = Gtk.PasswordEntry()
        self._token.set_name("claude-form-token")
        self._token.add_css_class("at-field")
        self._error = caption(EDITOR_MARGIN, "at-critical", name="claude-form-error")
        self._confirm = form_button(ButtonKind.ACCENT, editor.confirm, "claude-form-confirm")
        self._cancel = form_button(ButtonKind.STANDARD, editor.cancel, "claude-form-cancel")
        buttons = spaced(hbox(FORM_BUTTON_SPACING, self._confirm, self._cancel), FORM_BUTTONS_MARGIN)
        buttons.set_halign(Gtk.Align.END)
        self.widget = tree_form(
            self._title,
            self._help,
            self._name_label,
            self.name,
            spaced(hbox(0, self._token_label, self._get_token), FIELD_LABEL_MARGIN),
            self._token,
            self._error,
            buttons,
        )
        name_field = TextField(self.name, lambda: editor.name, self._put_name)
        token_field = TextField(self._token, lambda: editor.token, self._put_token)
        on_activate(self._token, editor.confirm)
        binder.watch(editor, "name", name_field.refresh)
        binder.watch(editor, "token", token_field.refresh)
        binder.watch(editor, ("error", "has_error"), self._show_error)
        binder.watch(editor, ("busy", "can_confirm"), lambda: self._confirm.set_sensitive(editor.can_confirm))

    def set_texts(self, t: Texts) -> None:
        self._title.set_label(t.add_title)
        self._help.set_label(t.add_help)
        self._name_label.set_label(t.add_name)
        self._token_label.set_label(t.add_token)
        self._get_token.set_text(t.add_get_token)
        self._confirm.set_text(t.add_button)
        self._cancel.set_text(t.cancel)

    def _put_name(self, text: str) -> None:
        self._editor.name = text

    def _put_token(self, text: str) -> None:
        self._editor.token = text

    def _show_error(self) -> None:
        self._error.set_label(self._editor.error or "")
        self._error.set_visible(self._editor.has_error)


class _FolderForm:
    """A new subscription with a folder: name, the risk (Antigravity), and what its folder starts with, copied from
    the master; Claude's links to its setup-token form. The texts come from the form, which knows its agent."""

    def __init__(self, editor: AddFolderEditor, binder: Binder) -> None:
        self._editor = editor
        self._seed_binder = binder.child()
        self._title = label("", "at-body", "at-strong")
        self._help = caption(EDITOR_MARGIN)
        self._use_token = CardButton(ButtonKind.TEXT, on_click=editor.use_token, name="folder-form-use-token")
        self._use_token.set_halign(Gtk.Align.START)
        self._warning = caption(EDITOR_MARGIN, "at-caution", name="folder-form-warning")
        self._name_label = spaced(label("", "at-body"), FIELD_LABEL_MARGIN)
        self.name = text_box("folder-form-name", _NAME_MAX_LENGTH)
        self._copy_label = spaced(label("", "at-body"), FIELD_LABEL_MARGIN)
        self._choices = vbox(0)
        self._nothing = caption(FIELD_LABEL_MARGIN)
        self._error = caption(EDITOR_MARGIN, "at-critical")
        self._confirm = form_button(ButtonKind.ACCENT, editor.confirm, "folder-form-confirm")
        self._cancel = form_button(ButtonKind.STANDARD, editor.cancel, "folder-form-cancel")
        buttons = spaced(hbox(FORM_BUTTON_SPACING, self._confirm, self._cancel), FORM_BUTTONS_MARGIN)
        buttons.set_halign(Gtk.Align.END)
        self.widget = tree_form(
            self._title,
            self._help,
            self._use_token,
            self._warning,
            self._name_label,
            self.name,
            self._copy_label,
            self._choices,
            self._nothing,
            self._error,
            buttons,
        )
        name_field = TextField(self.name, lambda: editor.name, self._put_name)
        on_activate(self.name, editor.confirm)
        binder.watch(
            editor, ("title", "help", "warning", "has_warning", "copy_field", "nothing_text"), self._show_texts
        )
        binder.watch(editor, "name", name_field.refresh)
        binder.watch(editor, ("agent", "can_use_token"), lambda: self._use_token.set_visible(editor.can_use_token))
        binder.watch(editor, "choices", self._rebuild_choices)
        binder.watch(editor, ("has_choices", "has_no_choices"), self._show_choices)
        binder.watch(editor, ("error", "has_error"), self._show_error)
        binder.watch(editor, ("busy", "can_confirm"), lambda: self._confirm.set_sensitive(editor.can_confirm))

    def set_texts(self, t: Texts) -> None:
        self._name_label.set_label(t.add_name)
        self._use_token.set_text(t.use_setup_token)
        self._confirm.set_text(t.codex_add_button)
        self._cancel.set_text(t.cancel)

    def _put_name(self, text: str) -> None:
        self._editor.name = text

    def _show_texts(self) -> None:
        editor = self._editor
        self._title.set_label(editor.title)
        self._help.set_label(editor.help)
        self._warning.set_label(editor.warning)
        self._warning.set_visible(editor.has_warning)
        self._copy_label.set_label(editor.copy_field)
        self._nothing.set_label(editor.nothing_text)

    def _show_choices(self) -> None:
        self._copy_label.set_visible(self._editor.has_choices)
        self._nothing.set_visible(self._editor.has_no_choices)

    def _show_error(self) -> None:
        self._error.set_label(self._editor.error or "")
        self._error.set_visible(self._editor.has_error)

    def _rebuild_choices(self) -> None:
        self._seed_binder.release()
        fill(self._choices, [self._choice(choice) for choice in self._editor.choices])

    def _choice(self, choice: SeedChoice) -> Gtk.Widget:
        """A check box per item to copy from the master (skills and rules checked at first)."""
        button = check_button(f"seed:{choice.item.key}", choice.text)
        check = Check(button, lambda: choice.is_checked, choice.toggle)
        self._seed_binder.watch(choice, "is_checked", check.refresh)
        return tag_model(button, choice)
