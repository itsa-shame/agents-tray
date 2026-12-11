"""The selected mapping under Settings › Machines' folders (the Windows client's
Components/Folders/FolderDetailsView.xaml;
FolderDetailsViewModel): its state (and a bar while the first copy goes on), the copy's path, the line endings and the
last history sync; Sync now and Open folder; the conflicts and the branches that moved on both sides, each with "Keep
this computer's" and "Keep the server's"; the problems worded with their raw detail; the own patterns (editable, Save
patterns) and git's rules.
"""

from __future__ import annotations

from gi.repository import Gtk, Pango

from agents_tray.design import icons
from agents_tray.presentation.folders.details_view_model import FolderDetailsViewModel
from agents_tray.presentation.folders.models import ConflictRow, ProblemRow
from agents_tray.ui.automation import tag_model
from agents_tray.ui.controls import ButtonKind, CardButton, Meter
from agents_tray.ui.machines.form import unselect_on_blur
from agents_tray.ui.machines.style import install_styles, show_level
from agents_tray.ui.settings.controls import Binder
from agents_tray.ui.settings.layout import (
    EDITOR_MARGIN,
    FORM_MARGIN,
    TABLE_CELL_PADDING,
    TABLE_HELP_MARGIN,
    TABLE_LABEL_MARGIN,
    caption,
    spaced,
    table,
)
from agents_tray.ui.theme import Theme
from agents_tray.ui.widgets import fill, hbox, label, vbox

PATTERNS_HEIGHT = 96
BUTTON_SPACING = 4


class FolderDetailsView(Gtk.Box):
    def __init__(self, theme: Theme, model: FolderDetailsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL, spacing=4)
        install_styles()
        self.set_name("folder-details")
        self._model = model
        self._typing = False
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
        self._build_patterns(binder)
        self._watch(binder)

    def _build_patterns(self, binder: Binder) -> None:
        model = self._model
        self._patterns_label = spaced(label("", "at-body"), TABLE_LABEL_MARGIN)
        self._patterns = Gtk.TextView(monospace=True, wrap_mode=Gtk.WrapMode.NONE)
        self._patterns.set_name("folder-patterns")
        self._patterns.add_css_class("at-mono")
        spaced(self._patterns, (8, 6, 8, 6))
        scroll = Gtk.ScrolledWindow()
        scroll.set_child(self._patterns)
        scroll.set_min_content_height(PATTERNS_HEIGHT)
        scroll.set_max_content_height(PATTERNS_HEIGHT)
        scroll.add_css_class("at-output")
        self._patterns.get_buffer().connect("changed", self._on_patterns_changed)
        self._patterns_help = label("", "at-caption", wrap=True)
        self._patterns_help.set_hexpand(True)
        self._save = CardButton(ButtonKind.STANDARD, name="folder-save-patterns", on_click=model.save_ignores)
        self._save.set_valign(Gtk.Align.START)
        self._patterns_error = caption(EDITOR_MARGIN, "at-critical", name="folder-patterns-error")
        self._git_label = spaced(label("", "at-body"), TABLE_LABEL_MARGIN)
        self._git_rules = Gtk.Label(xalign=0.0, yalign=0.0, selectable=True)
        self._git_rules.add_css_class("at-mono")
        self._git_rules.set_name("folder-git-rules")
        unselect_on_blur(self._git_rules)
        spaced(self._git_rules, (8, 6, 8, 6))
        git_scroll = Gtk.ScrolledWindow()
        git_scroll.set_child(self._git_rules)
        git_scroll.set_min_content_height(PATTERNS_HEIGHT)
        git_scroll.set_max_content_height(PATTERNS_HEIGHT)
        git_scroll.add_css_class("at-output")
        self._git = vbox(0, self._git_label, git_scroll)
        for child in (
            self._patterns_label,
            scroll,
            spaced(hbox(8, self._patterns_help, self._save), FORM_MARGIN),
            self._patterns_error,
            self._git,
        ):
            self.append(child)
        binder.watch(self._model, "ignores", self._show_patterns)

    def _watch(self, binder: Binder) -> None:
        model = self._model
        binder.watch(model, "t", self._texts)
        binder.watch(model, "has_folder", lambda: self.set_visible(model.has_folder))
        binder.watch(model, "status", self._show_status)
        binder.watch(model, ("percent", "has_percent"), self._show_percent)
        binder.watch(model, "facts", lambda: self._facts.set_label(model.facts))
        binder.watch(model, ("conflicts", "has_conflicts"), self._show_conflicts)
        binder.watch(model, ("problems", "has_problems"), self._show_problems)
        binder.watch(model, "ignores_changed", lambda: self._save.set_sensitive(model.ignores_changed))
        binder.watch(model, ("ignores_error", "has_ignores_error"), self._show_error)
        binder.watch(model, ("git_rules_text", "has_git_rules"), self._show_git_rules)

    def _texts(self) -> None:
        t = self._model.t
        self._exchange.set_text(t.exchange_now)
        self._open.set_tooltip_text(t.open_folder)
        self._conflicts_label.set_label(t.conflicts_field)
        self._conflicts_help.set_label(t.conflicts_help)
        self._problems_label.set_label(t.problems_field)
        self._patterns_label.set_label(t.ignores_field)
        self._patterns_help.set_label(t.ignores_help)
        self._save.set_text(t.save_ignores)
        self._git_label.set_label(t.git_rules_field)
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

    def _show_error(self) -> None:
        model = self._model
        self._patterns_error.set_label(model.ignores_error or "")
        self._patterns_error.set_visible(model.has_ignores_error)

    def _show_git_rules(self) -> None:
        model = self._model
        self._git.set_visible(model.has_git_rules)
        self._git_rules.set_label(model.git_rules_text)

    def _show_patterns(self) -> None:
        """The box follows the saved patterns, never while the person types into it."""
        if self._typing:
            return
        buffer = self._patterns.get_buffer()
        if buffer.get_text(buffer.get_start_iter(), buffer.get_end_iter(), False) != self._model.ignores:
            self._typing = True
            try:
                buffer.set_text(self._model.ignores)
            finally:
                self._typing = False

    def _on_patterns_changed(self, buffer: Gtk.TextBuffer) -> None:
        if self._typing:
            return
        self._typing = True
        try:
            self._model.ignores = buffer.get_text(buffer.get_start_iter(), buffer.get_end_iter(), False)
        finally:
            self._typing = False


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
