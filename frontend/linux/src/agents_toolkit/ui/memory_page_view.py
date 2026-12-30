"""The page open in the memory browser (docs/memory-browser/PLAN.md; the right side of the Windows client's
Components/Memory/MemoryBrowserView.xaml): its facts, its versions, what can be done with its text, and the text: as
Markdown, as written, in a box while it is edited, or what the chosen version changed."""

from __future__ import annotations

from gi.repository import Gtk, Pango

from agents_toolkit.presentation.memory.browser_list import MemoryDiffRow, MemoryVersionRow
from agents_toolkit.presentation.memory.page_view_model import MemoryPageViewModel
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind, CardButton
from agents_toolkit.ui.machines.form import mono, unselect_on_blur
from agents_toolkit.ui.markdown_view import MarkdownView
from agents_toolkit.ui.row_list import RowList
from agents_toolkit.ui.settings.controls import Binder
from agents_toolkit.ui.settings.layout import FORM_LABEL_SPACING, toggle_class
from agents_toolkit.ui.widgets import fill, hbox, label, vbox

_SPACING = 8
_VERSIONS_MAX_HEIGHT = 132
_TEXT_MARGIN = 8


def _fact(name: str, *classes: str) -> Gtk.Label:
    """A fact's value: one selectable line."""
    widget = Gtk.Label(xalign=0.0, selectable=True, hexpand=True, ellipsize=Pango.EllipsizeMode.END)
    for css_class in classes:
        widget.add_css_class(css_class)
    widget.set_name(name)
    unselect_on_blur(widget)
    return widget


def _scrolled(child: Gtk.Widget) -> Gtk.ScrolledWindow:
    return Gtk.ScrolledWindow(hscrollbar_policy=Gtk.PolicyType.NEVER, vexpand=True, child=child)


class MemoryPageView(Gtk.Box):
    def __init__(self, model: MemoryPageViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL, spacing=_SPACING)
        self._model = model
        self._updating = False
        self._shown_versions: tuple[MemoryVersionRow, ...] = ()
        self._shown_diff: tuple[MemoryDiffRow, ...] = ()
        self._choose = label("", "at-caption", wrap=True)
        self._title = Gtk.Label(xalign=0.0, selectable=True, wrap=True, wrap_mode=Pango.WrapMode.WORD_CHAR)
        self._title.add_css_class("title-3")
        self._title.set_name("memory-page-title")
        self._title.set_lines(2)
        self._title.set_ellipsize(Pango.EllipsizeMode.END)
        unselect_on_blur(self._title)
        self._facts = (
            (label("", "at-caption"), _fact("memory-page-added", "at-body")),
            (label("", "at-caption"), _fact("memory-page-changed", "at-body")),
            (label("", "at-caption"), _fact("memory-page-project", "at-caption")),
            (label("", "at-caption"), _fact("memory-page-kind", "at-caption")),
            (label("", "at-caption"), _fact("memory-page-path", "at-caption")),
            (label("", "at-caption"), _fact("memory-page-session", "at-caption")),
        )
        grid = Gtk.Grid(column_spacing=FORM_LABEL_SPACING, row_spacing=2)
        for row, (caption, value) in enumerate(self._facts):
            grid.attach(caption, 0, row, 1, 1)
            grid.attach(value, 1, row, 1, 1)
        self._error = label("", "at-caption", "at-caution", wrap=True, name="memory-page-error")

        self._versions_title = label("", "at-body", "at-strong")
        self._versions = vbox(0)
        self._versions.set_name("memory-page-versions")
        self._versions.add_css_class("at-memory-versions")
        versions = Gtk.ScrolledWindow(
            hscrollbar_policy=Gtk.PolicyType.NEVER,
            propagate_natural_height=True,
            max_content_height=_VERSIONS_MAX_HEIGHT,
            child=self._versions,
        )
        versions.add_css_class("at-output")
        self._versions_part = vbox(4, self._versions_title, versions)

        self._edit = CardButton(ButtonKind.STANDARD, on_click=model.edit, name="memory-page-edit")
        self._mode = CardButton(ButtonKind.STANDARD, on_click=model.toggle_mode, name="memory-page-mode")
        self._read_only = label("", "at-caption", "at-tertiary", name="memory-page-read-only")
        self._save = CardButton(ButtonKind.ACCENT, on_click=model.save, name="memory-page-save")
        self._save_over = CardButton(ButtonKind.STANDARD, on_click=model.save_over, name="memory-page-save-over")
        self._cancel = CardButton(ButtonKind.STANDARD, on_click=model.end_edit, name="memory-page-cancel")
        self._session_note = label("", "at-caption", "at-tertiary", name="memory-page-session-note")
        actions = hbox(
            _SPACING,
            self._edit,
            self._mode,
            self._read_only,
            self._save,
            self._save_over,
            self._cancel,
            self._session_note,
        )

        self._markdown = MarkdownView("memory-page-markdown")
        self._source = mono("memory-page-body", wrap=True)
        self._source.set_valign(Gtk.Align.START)
        self._editor = Gtk.TextView(monospace=True, wrap_mode=Gtk.WrapMode.WORD_CHAR)
        self._editor.add_css_class("at-editor")
        self._editor.set_name("memory-page-editor")
        self._editor.get_buffer().connect("changed", self._on_typed)
        self._diff = RowList(_diff_line, "memory-page-diff")
        self._same = label("", "at-caption", wrap=True, name="memory-page-same")
        self._same.set_valign(Gtk.Align.START)
        self._markdown_part = _scrolled(self._markdown)
        self._source_part = _scrolled(self._source)
        self._editor_part = _scrolled(self._editor)
        self._diff_part = _scrolled(self._diff.widget)
        inside = vbox(0, self._same, self._markdown_part, self._source_part, self._editor_part, self._diff_part)
        for side in (inside.set_margin_start, inside.set_margin_end, inside.set_margin_top, inside.set_margin_bottom):
            side(_TEXT_MARGIN)
        text = vbox(0, inside)
        text.add_css_class("at-output")
        text.set_vexpand(True)

        self._page = vbox(_SPACING, self._title, grid, self._error, self._versions_part, actions, text)
        self._page.set_vexpand(True)
        self.append(self._choose)
        self.append(self._page)
        binder.watch(model, "t", self._show_captions)
        binder.watch(model, ("page", "title", "added_text", "changed_text", "session_text"), self._show_facts)
        binder.watch(model, ("versions", "has_versions"), self._show_versions)
        binder.watch(
            model,
            (
                "body",
                "diff",
                "mode_text",
                "shows_markdown",
                "shows_source",
                "shows_diff",
                "is_diff_empty",
                "can_edit",
                "is_read_only",
                "is_editing",
                "can_save",
                "is_conflict",
                "shows_session_note",
                "error",
            ),
            self._show_text,
        )
        binder.watch(model, "draft", self._show_draft)
        binder.connect(model.page_changed, self._scroll_to_top)

    def _show_captions(self) -> None:
        t = self._model.t
        self._choose.set_label(t.memory_browser_choose)
        names = (
            t.memory_page_added,
            t.memory_page_changed,
            t.memory_page_project,
            t.memory_page_kind,
            t.memory_page_path,
            t.memory_page_session,
        )
        for (caption, _value), name in zip(self._facts, names, strict=True):
            caption.set_label(name)
        self._versions_title.set_label(t.memory_page_versions)
        self._edit.set_text(t.memory_edit)
        self._read_only.set_label(t.memory_read_only)
        self._session_note.set_label(t.memory_session_note)
        self._save.set_text(t.memory_save)
        self._save_over.set_text(t.memory_save_over)
        self._cancel.set_text(t.cancel)
        self._same.set_label(t.memory_version_same)

    def _show_facts(self) -> None:
        model = self._model
        self._choose.set_visible(model.page is None)
        self._page.set_visible(model.page is not None)
        self._title.set_label(model.title)
        values = (
            model.added_text,
            model.changed_text,
            model.project_text,
            model.kind_text,
            model.path_text,
            model.session_text,
        )
        for (caption, value), text in zip(self._facts, values, strict=True):
            value.set_label(text)
            caption.set_visible(bool(text))
            value.set_visible(bool(text))

    def _show_versions(self) -> None:
        rows = self._model.versions
        self._versions_part.set_visible(self._model.has_versions)
        if rows != self._shown_versions:
            self._shown_versions = rows
            fill(self._versions, [self._version(row) for row in rows])

    def _version(self, row: MemoryVersionRow) -> Gtk.Widget:
        button = Gtk.Button(child=label(row.text, "at-caption"), has_frame=False)
        button.add_css_class("at-row")
        toggle_class(button, "at-selected", row.is_selected)
        button.set_name(row.id)

        def clicked(_button: Gtk.Button) -> None:
            self._model.choose_version(row.version_id)

        button.connect("clicked", clicked)
        return tag_model(button, row)

    def _show_text(self) -> None:
        model = self._model
        self._error.set_label(model.error or "")
        self._error.set_visible(model.error is not None)
        self._edit.set_visible(model.can_edit)
        self._mode.set_text(model.mode_text)
        self._mode.set_visible(model.shows_body)
        self._read_only.set_visible(model.is_read_only)
        self._session_note.set_visible(model.shows_session_note)
        self._save.set_visible(model.is_editing)
        self._save.set_sensitive(model.can_save)
        self._save_over.set_visible(model.is_conflict)
        self._cancel.set_visible(model.is_editing)
        if model.shows_markdown:
            self._markdown.show_markdown(model.body)
        if model.shows_source:
            self._source.set_label(model.body)
        self._markdown_part.set_visible(model.shows_markdown)
        self._source_part.set_visible(model.shows_source)
        self._editor_part.set_visible(model.is_editing)
        self._same.set_visible(model.is_diff_empty)
        self._diff_part.set_visible(model.shows_diff and not model.is_diff_empty)
        if model.diff != self._shown_diff:
            self._shown_diff = model.diff
            self._diff.show(model.diff)

    def _show_draft(self) -> None:
        """The draft set by the view model (an edit begins or ends); what is typed is there already."""
        buffer = self._editor.get_buffer()
        if _text_of(buffer) == self._model.draft:
            return
        self._updating = True
        try:
            buffer.set_text(self._model.draft)
            buffer.place_cursor(buffer.get_start_iter())
        finally:
            self._updating = False

    def _on_typed(self, buffer: Gtk.TextBuffer) -> None:
        if not self._updating:
            self._model.draft = _text_of(buffer)

    def _scroll_to_top(self) -> None:
        """Another page starts at its top, not where the last one was scrolled to."""
        for part in (self._markdown_part, self._source_part, self._diff_part):
            part.get_vadjustment().set_value(0)


def _text_of(buffer: Gtk.TextBuffer) -> str:
    return buffer.get_text(buffer.get_start_iter(), buffer.get_end_iter(), False)


def _diff_line(row: MemoryDiffRow) -> Gtk.Widget:
    text = mono(wrap=True)
    text.set_label(row.text)
    if row.is_added:
        text.add_css_class("at-success")
    elif row.is_removed:
        text.add_css_class("at-critical")
    else:
        text.add_css_class("at-secondary")
    return text
