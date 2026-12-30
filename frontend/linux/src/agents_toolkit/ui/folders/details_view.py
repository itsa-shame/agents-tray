"""The selected mapping under Settings › Machines' folders (the Windows client's
Components/Folders/FolderDetailsView.xaml;
FolderDetailsViewModel): its state (and a bar while the first copy goes on), the copy's path, the line endings and the
last history sync; Sync now and Open folder; the conflicts and the branches that moved on both sides, each with "Keep
this computer's" and "Keep the server's"; the problems worded with their raw detail; how many own patterns it has with
"Own patterns…", which edits them beside git's rules in a sheet (patterns_sheet.py).
"""

from __future__ import annotations

from collections.abc import Callable

from gi.repository import Gtk, Pango

from agents_toolkit.design import icons
from agents_toolkit.presentation.folders.details_view_model import FolderDetailsViewModel
from agents_toolkit.presentation.folders.models import ConflictRow, ProblemRow
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind, CardButton, Meter
from agents_toolkit.ui.machines.form import unselect_on_blur
from agents_toolkit.ui.machines.style import install_styles, show_level
from agents_toolkit.ui.settings.controls import Binder
from agents_toolkit.ui.settings.layout import (
    FORM_MARGIN,
    TABLE_CELL_PADDING,
    TABLE_HELP_MARGIN,
    TABLE_LABEL_MARGIN,
    caption,
    spaced,
    table,
)
from agents_toolkit.ui.theme import Theme
from agents_toolkit.ui.widgets import fill, hbox, label, vbox

PATTERNS_HEIGHT = 96
BUTTON_SPACING = 4


class FolderDetailsView(Gtk.Box):
    def __init__(
        self, theme: Theme, model: FolderDetailsViewModel, binder: Binder, open_patterns: Callable[[], None]
    ) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL, spacing=4)
        install_styles()
        self.set_name("folder-details")
        self._model = model
        self._state = label("", "at-body", "at-strong", wrap=True, name="folder-state")
        self._state.set_max_width_chars(1)
        self._state.set_hexpand(True)
        self._bar = Meter(theme)
        spaced(self._bar, (0, 4, 0, 4))
        self._facts = Gtk.Label(xalign=0.0, selectable=True, wrap=True)
        self._facts.add_css_class("at-body")
        self._facts.set_wrap_mode(Pango.WrapMode.WORD_CHAR)
        # Wraps at the width it is given: a long copy path must not push Sync now and Open folder out.
        self._facts.set_max_width_chars(1)
        self._facts.set_hexpand(True)
        self._facts.set_name("folder-facts")
        unselect_on_blur(self._facts)
        facts = vbox(0, self._state, self._bar, self._facts)
        facts.set_hexpand(True)
        self._exchange = CardButton(ButtonKind.STANDARD, name="folder-exchange", on_click=model.exchange)
        self._exchange.keep_whole()
        self._open = CardButton(ButtonKind.ICON, icon=icons.FOLDER, name="folder-open", on_click=model.open_local)
        buttons = hbox(BUTTON_SPACING, self._exchange, self._open)
        buttons.set_valign(Gtk.Align.START)
        self.append(hbox(8, facts, buttons))
        self._conflicts_label = spaced(label("", "at-body"), TABLE_LABEL_MARGIN)
        self._conflict_rows = vbox(0)
        self._conflict_rows.set_name("folder-conflicts")
        self._conflicts_help = caption(TABLE_HELP_MARGIN)
        self._conflicts = vbox(0, self._conflicts_label, table(self._conflict_rows), self._conflicts_help)
        self.append(self._conflicts)
        self._problems_label = spaced(label("", "at-body"), TABLE_LABEL_MARGIN)
        self._problem_rows = vbox(0)
        self._problem_rows.set_name("folder-problems")
        self._problems = vbox(0, self._problems_label, self._problem_rows)
        self.append(self._problems)
        self._build_patterns(open_patterns)
        self._watch(binder)

    def _build_patterns(self, open_patterns: Callable[[], None]) -> None:
        """How many own patterns the folder has, and "Own patterns…", which opens their sheet (patterns_sheet.py)."""
        self._patterns_summary = label("", "at-body", name="folder-patterns-summary")
        self._patterns_summary.set_valign(Gtk.Align.CENTER)
        self._patterns_open = CardButton(ButtonKind.STANDARD, name="folder-patterns-open", on_click=open_patterns)
        self.append(spaced(hbox(8, self._patterns_summary, self._patterns_open), FORM_MARGIN))

    def _watch(self, binder: Binder) -> None:
        model = self._model
        binder.watch(model, "t", self._texts)
        binder.watch(model, "has_folder", lambda: self.set_visible(model.has_folder))
        binder.watch(model, "status", self._show_status)
        binder.watch(model, ("percent", "has_percent"), self._show_percent)
        binder.watch(model, "facts", lambda: self._facts.set_label(model.facts))
        binder.watch(model, ("conflicts", "has_conflicts"), self._show_conflicts)
        binder.watch(model, ("problems", "has_problems"), self._show_problems)
        binder.watch(model, "ignores_summary", lambda: self._patterns_summary.set_label(model.ignores_summary))

    def _texts(self) -> None:
        t = self._model.t
        self._exchange.set_text(t.exchange_now)
        self._open.set_tooltip_text(t.open_folder)
        self._conflicts_label.set_label(t.conflicts_field)
        self._conflicts_help.set_label(t.conflicts_help)
        self._problems_label.set_label(t.problems_field)
        self._patterns_open.set_text(t.open_ignores)
        self._show_conflicts()

    def _show_status(self) -> None:
        status = self._model.status
        self._state.set_label(status.text)
        show_level(self._state, status.level)

    def _show_percent(self) -> None:
        model = self._model
        self._bar.set_visible(model.has_percent)
        self._bar.set_value(model.percent if model.percent is not None else 0.0, False)

    def _show_conflicts(self) -> None:
        model = self._model
        self._conflicts.set_visible(model.has_conflicts)
        fill(self._conflict_rows, [self._conflict(item) for item in model.conflicts])

    def _conflict(self, item: ConflictRow) -> Gtk.Widget:
        model = self._model
        key = item.key
        name = label(item.name, "at-body", ellipsize=Pango.EllipsizeMode.MIDDLE)
        name.set_tooltip_text(item.name)
        text = vbox(0, name, label(item.text, "at-caption", wrap=True))
        text.set_hexpand(True)
        local = CardButton(
            ButtonKind.STANDARD, item.keep_local_text, name="keep-local", on_click=lambda: model.keep_local(key)
        )
        server = CardButton(
            ButtonKind.STANDARD, item.keep_server_text, name="keep-server", on_click=lambda: model.keep_server(key)
        )
        buttons = hbox(BUTTON_SPACING, local, server)
        buttons.set_valign(Gtk.Align.CENTER)
        line = spaced(hbox(8, text, buttons), TABLE_CELL_PADDING)
        line.set_name(item.id)
        return tag_model(line, item)

    def _show_problems(self) -> None:
        model = self._model
        self._problems.set_visible(model.has_problems)
        fill(self._problem_rows, [_problem(item) for item in model.problems])


def _problem(item: ProblemRow) -> Gtk.Widget:
    """A problem in words (critical), its raw detail under it in monospace."""
    text = label(item.text, "at-body", "at-critical", wrap=True)
    box = vbox(0, text)
    if item.has_detail:
        detail = Gtk.Label(label=item.detail, xalign=0.0, selectable=True, wrap=True)
        detail.set_wrap_mode(Pango.WrapMode.WORD_CHAR)
        detail.add_css_class("at-mono")
        box.append(detail)
    spaced(box, (0, 0, 0, 6))
    box.set_name(item.id)
    return tag_model(box, item)
