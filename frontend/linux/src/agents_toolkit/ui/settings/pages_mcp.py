"""Settings › Agents › MCP server (WinUI/Components/Mcp/McpPage.xaml, docs/mcp-tokens/PLAN.md): the tokens that say
what agents may do with other agents through the tray's own MCP server ("+ − ✎" and the two copies; "+", ✎ and a double
click open the token's sheet, token_sheet.py)."""

from __future__ import annotations

from gi.repository import Gtk

from agents_toolkit.design import icons
from agents_toolkit.presentation.settings.tokens_page import TokenRow
from agents_toolkit.presentation.settings.view_model import SettingsViewModel
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind, CardButton
from agents_toolkit.ui.settings.controls import Binder, DoubleTap, on_every_tap
from agents_toolkit.ui.settings.layout import (
    HELP_MARGIN,
    TABLE_HELP_MARGIN,
    TABLE_LABEL_MARGIN,
    TOKEN_NAME_COLUMN,
    TOKEN_RIGHTS_COLUMN,
    Header,
    caption,
    cell,
    cell_label,
    empty_note,
    match_label,
    row,
    set_match,
    spaced,
    table,
    table_line,
    toolbar,
    wrapping_cell_label,
)
from agents_toolkit.ui.widgets import fill, label, vbox


class McpPage(Gtk.Box):
    def __init__(self, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._help = caption(HELP_MARGIN, name="mcp-help")
        self._field = spaced(match_label("at-body"), TABLE_LABEL_MARGIN)
        self._add = CardButton(ButtonKind.ICON, icon=icons.PLUS, on_click=model.add_token, name="tokens-add")
        self._remove = CardButton(ButtonKind.ICON, icon=icons.MINUS, on_click=model.remove_token, name="tokens-remove")
        self._edit = CardButton(ButtonKind.ICON, icon=icons.RENAME, on_click=self._edit_selected, name="tokens-edit")
        self._copy = CardButton(ButtonKind.TEXT, on_click=model.copy_token, name="tokens-copy")
        self._copy_entry = CardButton(ButtonKind.TEXT, on_click=model.copy_token_entry, name="tokens-copy-entry")
        self._note = label("", "at-caption", name="tokens-note")
        self._note.set_valign(Gtk.Align.CENTER)
        self._taps = DoubleTap()
        self._header = Header((TOKEN_NAME_COLUMN, TOKEN_RIGHTS_COLUMN, None))
        self._rows = vbox(0)
        self._rows.set_name("tokens-rows")
        self._empty = empty_note("tokens-empty")
        self._tokens_help = caption(TABLE_HELP_MARGIN, name="tokens-help")
        for child in (
            self._help,
            self._field,
            table(
                toolbar(self._add, self._remove, self._edit, self._copy, self._copy_entry, self._note),
                table_line(),
                self._header.widget,
                self._rows,
                self._empty,
            ),
            self._tokens_help,
        ):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(model, ("token_rows", "has_no_tokens"), self._rebuild)
        binder.watch(model, ("can_edit_token", "can_copy_token"), self._show_state)
        binder.watch(model, "token_note", lambda: self._note.set_label(model.token_note))
        binder.watch(model, "highlight", lambda: set_match(self._field, model.highlight.mcp))

    def _texts(self) -> None:
        t = self._model.t
        self._help.set_label(t.mcp_help)
        self._field.set_label(t.tokens_field)
        self._add.set_tooltip_text(t.add_token)
        self._remove.set_tooltip_text(t.remove_token)
        self._edit.set_tooltip_text(t.edit_token)
        self._copy.set_text(t.copy_token)
        self._copy_entry.set_text(t.copy_token_entry)
        self._copy_entry.set_tooltip_text(t.copy_token_entry_help)
        self._header.set_texts(t.column_name, t.column_token_rights, t.column_token_subscriptions)
        self._empty.set_label(t.no_tokens)
        self._tokens_help.set_label(t.tokens_help)

    def _show_state(self) -> None:
        model = self._model
        self._remove.set_sensitive(model.can_edit_token)
        self._edit.set_sensitive(model.can_edit_token)
        self._copy.set_sensitive(model.can_copy_token)
        self._copy_entry.set_sensitive(model.can_copy_token)

    def _edit_selected(self) -> None:
        self._model.edit_token()

    def _rebuild(self) -> None:
        none = self._model.has_no_tokens
        self._header.widget.set_visible(not none)
        self._empty.set_visible(none)
        fill(self._rows, [self._row(item) for item in self._model.token_rows])

    def _row(self, item: TokenRow) -> Gtk.Widget:
        model = self._model
        name = cell_label()
        name.set_label(item.name)
        rights = wrapping_cell_label("at-secondary")
        rights.set_label(item.rights)
        subscriptions = wrapping_cell_label("at-secondary")
        subscriptions.set_label(item.subscriptions)

        def tap() -> None:
            if self._taps.is_double(item.id):
                model.edit_token(item.id)
            else:
                model.select_token(item.id)

        widget = row(
            [
                cell(name, TOKEN_NAME_COLUMN, "name"),
                cell(rights, TOKEN_RIGHTS_COLUMN, "rights"),
                cell(subscriptions, None, "subscriptions"),
            ],
            selected=item.is_selected,
            name=item.row_id,
        )
        on_every_tap(widget, tap)
        return tag_model(widget, item)
