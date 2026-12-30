"""The review before a folder's first copy to a server (decisions 18 and 19; the Windows client's
Components/Folders/FolderReviewView.xaml; FolderReviewViewModel): what the folder is, git's rules and the paths git
ignores now (shown, not edited), the own patterns (one a line, editable), the CRLF question with LF recommended (refused
while the tree has uncommitted changes), the first pass's note for a launch, then "Copy and start" (a launch) or "Copy"
(from the settings) and Cancel. The window and what its close means are the controller's.
"""

from __future__ import annotations

from collections.abc import Callable

from gi.repository import Gtk

from agents_toolkit.presentation.folders.review_view_model import FolderReviewViewModel
from agents_toolkit.ui.automation import tag_state
from agents_toolkit.ui.controls import ButtonKind
from agents_toolkit.ui.machines.form import footer, footer_button, listing_box, mono, output_box, page_scroll, wrapped
from agents_toolkit.ui.machines.style import install_styles
from agents_toolkit.ui.settings.controls import Binder, Check, RadioGroup, check_button
from agents_toolkit.ui.settings.layout import EDITOR_MARGIN, FIELD_LABEL_MARGIN, SECTION_MARGIN, spaced
from agents_toolkit.ui.widgets import label, vbox

REVIEW_WINDOW_SIZE = (640, 640)
"""The review window: a repository's rules and the CRLF question in sight (FolderReviewView.WindowSize)."""
REVIEW_SPACING = 6


def detailed_button(name: str, text: str, detail: str) -> Gtk.CheckButton:
    """RadioRow with a detail line under its text (none when empty); both wrap (the details are sentences)."""
    button = check_button(name)
    # The row takes the window's width: its texts ask for none of their own and wrap there.
    button.set_halign(Gtk.Align.FILL)
    button.set_hexpand(True)
    title = wrapped("at-body")
    title.set_label(text)
    line = wrapped("at-caption")
    line.set_label(detail)
    line.set_visible(bool(detail))
    button.set_child(vbox(0, title, line))
    tag_state(button, lambda: {"detail": detail})
    return button


class FolderReviewView(Gtk.Box):
    def __init__(self, model: FolderReviewViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        install_styles()
        self.model = model
        self._typing = False
        t = model.t
        content = vbox(REVIEW_SPACING, *self._build_folder(), *self._build_patterns(), self._build_crlf())
        note = spaced(wrapped("at-body"), EDITOR_MARGIN)
        note.set_label(t.review_first_pass_note)
        note.set_visible(model.for_launch)
        self._error = wrapped("at-body", "at-critical", name="review-error")
        content.append(note)
        content.append(self._error)
        scroll = page_scroll(content)
        self._confirm = footer_button(ButtonKind.ACCENT, model.confirm, "review-confirm")
        self._confirm.set_text(model.confirm_text)
        cancel = footer_button(ButtonKind.STANDARD, model.cancel, "review-cancel")
        cancel.set_text(t.cancel)
        self.append(scroll)
        self.append(footer(None, self._confirm, cancel))
        binder.watch(model, "own_patterns", self._show_patterns)
        binder.watch(model, ("error", "has_error"), self._show_error)
        binder.watch(model, "is_busy", lambda: self._confirm.set_busy(model.is_busy))
        binder.watch(model, ("line_endings", "switch_to_lf", "keep_crlf"), self._group.refresh)

    def focus_first(self) -> None:
        """The focus on the confirm button: the review reads from its top (a focused listing or patterns box would
        scroll it away and select a listing's text)."""
        self._confirm.grab_focus()

    def _build_folder(self) -> tuple[Gtk.Widget, ...]:
        """The intro, what the folder is, git's rules and what git ignores now."""
        model = self.model
        t = model.t
        intro = wrapped("at-body", name="review-intro")
        intro.set_label(model.intro)
        kind = wrapped("at-caption")
        kind.set_label(model.kind_text)
        git = self._listing(t.git_rules_field, model.git_rules_text, "review-git-rules")
        git.set_visible(model.has_git_rules)
        ignored = self._listing(t.review_ignored_now, model.ignored_now_text, "review-ignored-now")
        ignored.set_visible(model.has_ignored_now)
        return intro, kind, git, ignored

    @staticmethod
    def _listing(title: str, text: str, name: str) -> Gtk.Widget:
        """A field's label over a monospace listing that scrolls past PatternsHeight."""
        heading = spaced(label(title, "at-body"), FIELD_LABEL_MARGIN)
        listing = mono(name, wrap=True)
        listing.set_label(text)
        return vbox(0, heading, listing_box(listing))

    def _build_patterns(self) -> tuple[Gtk.Widget, ...]:
        """The own patterns, one a line, and what they do."""
        t = self.model.t
        heading = spaced(label(t.ignores_field, "at-body"), FIELD_LABEL_MARGIN)
        self._patterns = Gtk.TextView(monospace=True, wrap_mode=Gtk.WrapMode.NONE)
        self._patterns.set_name("review-patterns")
        self._patterns.add_css_class("at-mono")
        self._patterns.get_buffer().connect("changed", self._on_patterns_changed)
        help_text = wrapped("at-caption")
        help_text.set_label(t.ignores_help)
        own = wrapped("at-caption", "at-caution")
        own.set_label(t.review_own_help)
        return heading, output_box(self._patterns, fixed=True), help_text, own

    def _build_crlf(self) -> Gtk.Widget:
        """The line-ending question of a CRLF tree: LF recommended, refused while there are uncommitted changes."""
        model = self.model
        t = model.t
        title = spaced(label(t.review_crlf_title, "at-body", "at-strong"), SECTION_MARGIN)
        text = wrapped("at-body")
        text.set_label(model.crlf_text)
        lf = detailed_button("review-crlf:Lf", t.review_crlf_lf, t.review_crlf_lf_detail)
        lf.set_sensitive(model.lf_allowed)
        crlf = detailed_button("review-crlf:Crlf", t.review_crlf_keep, t.review_crlf_keep_detail)
        self._group = RadioGroup()
        Check(lf, lambda: model.switch_to_lf, model.choose_lf, self._group)
        Check(crlf, lambda: model.keep_crlf, model.choose_crlf, self._group)
        uncommitted = wrapped("at-body", "at-caution", name="review-crlf-uncommitted")
        uncommitted.set_label(t.review_crlf_uncommitted)
        uncommitted.set_visible(model.lf_blocked)
        box = vbox(REVIEW_SPACING, title, text, lf, crlf, uncommitted)
        box.set_name("review-crlf")
        box.set_visible(model.has_crlf)
        return box

    def _show_error(self) -> None:
        self._error.set_label(self.model.error or "")
        self._error.set_visible(self.model.has_error)

    def _show_patterns(self) -> None:
        """The box follows the view model's patterns, never while the person types into it."""
        if self._typing:
            return
        buffer = self._patterns.get_buffer()
        if _text_of(buffer) != self.model.own_patterns:
            self._edit(lambda: buffer.set_text(self.model.own_patterns))

    def _on_patterns_changed(self, buffer: Gtk.TextBuffer) -> None:
        if self._typing:
            return
        text = _text_of(buffer)

        def put() -> None:
            self.model.own_patterns = text

        self._edit(put)

    def _edit(self, change: Callable[[], None]) -> None:
        """One side's change without the other's echo."""
        self._typing = True
        try:
            change()
        finally:
            self._typing = False


def _text_of(buffer: Gtk.TextBuffer) -> str:
    return buffer.get_text(buffer.get_start_iter(), buffer.get_end_iter(), False)
