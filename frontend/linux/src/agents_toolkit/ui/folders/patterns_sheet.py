"""A folder's own patterns in their sheet (docs/settings-sheets/PLAN.md; the Windows client's
Components/Folders/PatternsSheet.xaml): the patterns one a line with how they read, the refusal of a save, and git's
rules for a repository. The box follows the saved patterns, never while the person types into it. The frame
(sheet_frame.py) has the title and the buttons (Save patterns, Cancel)."""

from __future__ import annotations

from gi.repository import Gtk

from agents_toolkit.presentation.folders.patterns_sheet import PatternsSheet
from agents_toolkit.ui.machines.form import unselect_on_blur
from agents_toolkit.ui.machines.style import install_styles
from agents_toolkit.ui.settings.controls import Binder
from agents_toolkit.ui.settings.layout import EDITOR_MARGIN, TABLE_LABEL_MARGIN, caption, spaced
from agents_toolkit.ui.widgets import label, vbox

_RULES_HEIGHT = 96


class PatternsSheetView:
    def __init__(self, sheet: PatternsSheet, binder: Binder) -> None:
        install_styles()
        self._sheet = sheet
        model = sheet.details
        t = model.t
        self._typing = False
        help_text = label(t.ignores_help, "at-caption", wrap=True)
        self._patterns = Gtk.TextView(monospace=True, wrap_mode=Gtk.WrapMode.NONE)
        self._patterns.set_name("folder-patterns")
        self._patterns.add_css_class("at-mono")
        spaced(self._patterns, (8, 6, 8, 6))
        scroll = Gtk.ScrolledWindow(vexpand=True)
        scroll.set_child(self._patterns)
        scroll.add_css_class("at-output")
        self._patterns.get_buffer().connect("changed", self._on_patterns_changed)
        self._error = caption(EDITOR_MARGIN, "at-critical", name="folder-patterns-error")
        git_label = spaced(label(t.git_rules_field, "at-body"), TABLE_LABEL_MARGIN)
        self._git_rules = Gtk.Label(xalign=0.0, yalign=0.0, selectable=True)
        self._git_rules.add_css_class("at-mono")
        self._git_rules.set_name("folder-git-rules")
        unselect_on_blur(self._git_rules)
        spaced(self._git_rules, (8, 6, 8, 6))
        git_scroll = Gtk.ScrolledWindow()
        git_scroll.set_child(self._git_rules)
        git_scroll.set_min_content_height(_RULES_HEIGHT)
        git_scroll.set_max_content_height(_RULES_HEIGHT)
        git_scroll.add_css_class("at-output")
        self._git = vbox(0, git_label, git_scroll)
        self.widget = vbox(0, help_text, scroll, self._error, self._git)
        self.widget.set_vexpand(True)
        binder.watch(model, "ignores", self._show_patterns)
        binder.watch(model, ("ignores_error", "has_ignores_error"), self._show_error)
        binder.watch(model, ("git_rules_text", "has_git_rules"), self._show_git_rules)

    def _show_error(self) -> None:
        model = self._sheet.details
        self._error.set_label(model.ignores_error or "")
        self._error.set_visible(model.has_ignores_error)

    def _show_git_rules(self) -> None:
        model = self._sheet.details
        self._git.set_visible(model.has_git_rules)
        self._git_rules.set_label(model.git_rules_text)

    def _show_patterns(self) -> None:
        """The box follows the patterns, never while the person types into it."""
        if self._typing:
            return
        buffer = self._patterns.get_buffer()
        ignores = self._sheet.details.ignores
        if buffer.get_text(buffer.get_start_iter(), buffer.get_end_iter(), False) != ignores:
            self._typing = True
            try:
                buffer.set_text(ignores)
            finally:
                self._typing = False

    def _on_patterns_changed(self, buffer: Gtk.TextBuffer) -> None:
        if self._typing:
            return
        self._typing = True
        try:
            self._sheet.details.ignores = buffer.get_text(buffer.get_start_iter(), buffer.get_end_iter(), False)
        finally:
            self._typing = False
