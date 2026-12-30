"""The keyboard shortcuts page, like an IDE's keymap (UI/Components/Settings/SettingsView.xaml, Keyboard shortcuts).

A toolbar (expand all, collapse all, record the selected action's shortcut, remove it; the filter and "find by
shortcut" on the right), then the actions in folders, each with its keys as a key cap. A click on an action selects
it, a double click records its shortcut; a click on a folder opens or closes it. The tree has the page only where the
platform has global shortcuts (not on Linux); it is ported with the rest.
"""

from __future__ import annotations

from gi.repository import Gtk

from agents_toolkit.design import icons
from agents_toolkit.presentation.settings.rows import ShortcutRow
from agents_toolkit.presentation.settings.view_model import SettingsViewModel
from agents_toolkit.protocol.models import HotkeyAction
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind, CardButton
from agents_toolkit.ui.settings.controls import (
    Binder,
    DoubleTap,
    TextField,
    clearable,
    enum_id,
    on_every_tap,
    text_box,
)
from agents_toolkit.ui.settings.layout import (
    FORM_LABEL_SPACING,
    TABLE_HELP_MARGIN,
    TABLE_TOOLBAR_SPACING,
    Margin,
    caption,
    empty_note,
    glyph,
    match_caption,
    match_label,
    row,
    set_match,
    spaced,
    table,
    toggle_class,
)
from agents_toolkit.ui.widgets import fill, hbox, label, on_click, vbox

_TOOLBAR_MARGIN: Margin = (0, 4, 0, 8)
_FILTER_WIDTH = 220
_TREE_PADDING: Margin = (0, 4, 0, 4)
_GROUP_PADDING: Margin = (8, 5, 8, 5)
_ACTION_PADDING: Margin = (60, 5, 8, 5)
_ICON_SPACING = 6


class ShortcutsPage(Gtk.Box):
    def __init__(self, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._taps = DoubleTap()
        self._expand = CardButton(ButtonKind.ICON, icon=icons.EXPAND_ALL, on_click=model.expand_all_shortcuts)
        self._collapse = CardButton(ButtonKind.ICON, icon=icons.COLLAPSE_ALL, on_click=model.collapse_all_shortcuts)
        self._edit = CardButton(ButtonKind.ICON, icon=icons.RENAME, on_click=model.edit_shortcut)
        self._remove = CardButton(ButtonKind.ICON, icon=icons.MINUS, on_click=model.remove_shortcut)
        actions = hbox(TABLE_TOOLBAR_SPACING, self._expand, self._collapse, self._edit, self._remove)
        actions.set_valign(Gtk.Align.CENTER)
        actions.set_hexpand(True)
        self._filter = clearable(text_box("shortcuts-filter"))
        self._filter.set_hexpand(False)
        self._filter.set_size_request(_FILTER_WIDTH, -1)
        filter_field = TextField(self._filter, lambda: model.shortcut_filter, self._put_filter)
        self._find = CardButton(ButtonKind.ICON, icon=icons.KEYBOARD, on_click=model.find_shortcut)
        self._find.set_valign(Gtk.Align.CENTER)
        self._rows = vbox(0)
        self._empty = empty_note()
        self._help = match_caption(TABLE_HELP_MARGIN)
        self.append(spaced(hbox(TABLE_TOOLBAR_SPACING, actions, self._filter, self._find), _TOOLBAR_MARGIN))
        self.append(table(spaced(vbox(0, self._rows, self._empty), _TREE_PADDING)))
        self.append(self._help)
        binder.watch(model, "t", self._texts)
        binder.watch(model, "shortcut_filter", filter_field.refresh)
        binder.watch(model, "shortcut_rows", self._rebuild)
        binder.watch(
            model,
            ("has_no_shortcut_rows", "can_edit_shortcut", "can_remove_shortcut", "is_finding_shortcut"),
            self._show_state,
        )
        binder.watch(model, "highlight", lambda: set_match(self._help, model.highlight.shortcuts))

    def _texts(self) -> None:
        t = self._model.t
        self._expand.set_tooltip_text(t.expand_all)
        self._collapse.set_tooltip_text(t.collapse_all)
        self._edit.set_tooltip_text(t.edit_shortcut)
        self._remove.set_tooltip_text(t.remove_shortcut)
        self._filter.set_placeholder_text(t.shortcut_filter)
        self._find.set_tooltip_text(t.find_by_shortcut)
        self._empty.set_label(t.nothing_to_show)
        self._help.set_label(t.hotkeys_help)

    def _show_state(self) -> None:
        model = self._model
        self._empty.set_visible(model.has_no_shortcut_rows)
        self._edit.set_sensitive(model.can_edit_shortcut)
        self._remove.set_sensitive(model.can_remove_shortcut)
        # "Find by shortcut" is accent while it waits for keys.
        finding = model.is_finding_shortcut
        toggle_class(self._find, ButtonKind.ICON_ACCENT.value, finding)
        toggle_class(self._find, ButtonKind.ICON.value, not finding)

    def _put_filter(self, text: str) -> None:
        self._model.shortcut_filter = text

    def _rebuild(self) -> None:
        rows: list[Gtk.Widget] = []
        for item in self._model.shortcut_rows:
            action = item.action
            rows.append(self._group_row(item) if action is None else self._action_row(item, action))
        fill(self._rows, rows)

    def _group_row(self, item: ShortcutRow) -> Gtk.Widget:
        """A folder: chevron, folder icon, name; a tap opens or closes it."""
        group = item.group
        chevron = glyph(icons.CHEVRON_DOWN if item.is_expanded else icons.CHEVRON_RIGHT)
        content = spaced(
            hbox(_ICON_SPACING, chevron, glyph(icons.FOLDER), label(item.title, "at-body")), _GROUP_PADDING
        )
        widget = row([content])
        on_click(widget, lambda: self._model.toggle_shortcut_group(group))
        return widget

    def _action_row(self, item: ShortcutRow, action: HotkeyAction) -> Gtk.Widget:
        """An action: its name and keys (a key cap, accent while recording, or "Not set"), a problem under them."""
        title = match_label("at-body")
        title.set_label(item.title)
        title.set_hexpand(True)
        set_match(title, item.is_match)
        line = hbox(FORM_LABEL_SPACING, title)
        if item.show_keys:
            cap = hbox(0, label(item.keys, "at-title-bar"))
            cap.add_css_class("at-key-cap")
            toggle_class(cap, "at-recording", item.is_recording)
            cap.set_valign(Gtk.Align.CENTER)
            line.append(cap)
        elif item.show_not_set:
            line.append(label(item.keys, "at-caption", "at-tertiary"))
        content = vbox(0, line)
        if item.problem is not None:
            problem = caption((0, 0, 0, 0), "at-critical")
            problem.set_label(item.problem)
            content.append(problem)
        widget = row([spaced(content, _ACTION_PADDING)], selected=item.is_selected, name=f"shortcut:{enum_id(action)}")
        on_every_tap(widget, lambda: self._tap(action))
        return tag_model(widget, item)

    def _tap(self, action: HotkeyAction) -> None:
        if self._taps.is_double(action):
            self._model.record(action)
        else:
            self._model.select_shortcut(action)
