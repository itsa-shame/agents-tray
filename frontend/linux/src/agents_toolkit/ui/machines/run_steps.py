"""A setup's, an update's or a clean's run (the Windows client's Components/Machines/RunStepsView.xaml; RunViewModel):
the steps in a hairline box, each with its mark (a spinner while it runs, a tick when done, a dash when skipped or not
available here, a warning when it failed, an open circle while it waits) and a note; under it the output of the running
(else the failed) step, shown on demand in a monospace box that keeps its end in sight (a fixed height, or the window's
free height in a window of its own), its lines coloured by what they say (OutputColorizer) and a copy button in its
corner; then, after a failure, the reason worded with what to do and its raw detail, which has a copy button too.
"""

from __future__ import annotations

from gi.repository import Gdk, GLib, Gtk, Pango

from agents_toolkit.design import icons
from agents_toolkit.presentation.machines.models import RunStepRow
from agents_toolkit.presentation.machines.output_colorizer import OutputColorizer, OutputKind, OutputSpan
from agents_toolkit.presentation.machines.run_view_model import RunViewModel
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind, CardButton, Glyph
from agents_toolkit.ui.machines.form import unselect_on_blur
from agents_toolkit.ui.machines.style import install_styles
from agents_toolkit.ui.settings.controls import Binder
from agents_toolkit.ui.settings.layout import EDITOR_MARGIN, spaced, table
from agents_toolkit.ui.widgets import fill, hbox, label, margins, vbox

RUN_MARK_SIZE = 16
RUN_STEP_SPACING = 10
RUN_STEP_PADDING = (10, 4, 10, 4)
RUN_STEPS_PADDING = 4
OUTPUT_HEIGHT = 160
COPIED_FOR_MS = 1500
"""How long a copy button shows its tick (or its warning) before its copy icon comes back."""

_KIND_CLASSES: dict[OutputKind, tuple[str, ...]] = {
    OutputKind.QUIET: ("at-tertiary",),
    OutputKind.ERROR: ("at-critical",),
    OutputKind.WARNING: ("at-caution",),
    OutputKind.SUCCESS: ("at-success",),
    OutputKind.LINK: ("at-accent-text",),
}
"""The theme's classes whose colour each kind of output takes (read from probe labels: the theme may change)."""


def _mark(item: RunStepRow) -> Gtk.Widget:
    """The step's state as a mark in a fixed column."""
    if item.is_running:
        spinner = Gtk.Spinner(spinning=True)
        spinner.set_size_request(RUN_MARK_SIZE, RUN_MARK_SIZE)
        return spinner
    if item.is_done:
        glyph = Glyph(icons.CHECK)
        glyph.add_css_class("at-success")
    elif item.is_failed:
        glyph = Glyph(icons.WARNING)
        glyph.add_css_class("at-critical")
    elif item.is_passed:
        glyph = Glyph(icons.MINUS)
        glyph.add_css_class("at-tertiary")
    else:
        glyph = Glyph(icons.PENDING)
        glyph.add_css_class("at-tertiary")
    return glyph


def step_row(item: RunStepRow) -> Gtk.Widget:
    """A step (`run-step:<key>`): its mark, its name (strong while current, faint while waiting), its note."""
    mark = Gtk.Box()
    mark.set_size_request(RUN_MARK_SIZE, RUN_MARK_SIZE)
    mark.set_valign(Gtk.Align.CENTER)
    mark.append(_mark(item))
    name = label(item.name, "at-body", *(("at-strong",) if item.is_current else ()))
    name.set_hexpand(True)
    if item.is_waiting:
        name.add_css_class("at-tertiary")
    line = hbox(RUN_STEP_SPACING, mark, name)
    if item.has_note:
        note = label(item.note, "at-caption", "at-tertiary")
        note.set_valign(Gtk.Align.CENTER)
        line.append(note)
    margins(line, *RUN_STEP_PADDING)
    line.set_name(f"run-step:{item.key}")
    return tag_model(line, item)


class RunStepsView(Gtk.Box):
    """The run's steps, its output (Show / Hide output) and its failure; `run` may be replaced (show_run)."""

    def __init__(self, binder: Binder, run: RunViewModel, fills_height: bool = False) -> None:
        """fills_height: the output takes the window's free height (Add machine, Clean) instead of OUTPUT_HEIGHT."""
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        install_styles()
        self._binder = binder.child()
        self._run = run
        self._rows = vbox(0)
        margins(self._rows, *(RUN_STEPS_PADDING,) * 4)
        steps = table(self._rows)
        steps.set_name("run-steps")
        self._toggle = CardButton(ButtonKind.TEXT, name="run-output-toggle", on_click=self._toggle_output)
        self._toggle.set_halign(Gtk.Align.START)
        margins(self._toggle, top=4)
        self._output = Gtk.Label(xalign=0.0, yalign=0.0, selectable=True)
        self._output.add_css_class("at-mono")
        self._output.set_name("run-output")
        unselect_on_blur(self._output)
        self._output.set_wrap(False)
        margins(self._output, 8, 6, 8, 6)
        self._scroll = Gtk.ScrolledWindow()
        self._scroll.set_policy(Gtk.PolicyType.AUTOMATIC, Gtk.PolicyType.AUTOMATIC)
        self._scroll.set_child(self._output)
        self._scroll.set_min_content_height(OUTPUT_HEIGHT)
        if fills_height:
            self.set_vexpand(True)
            self._scroll.set_vexpand(True)
        else:
            self._scroll.set_max_content_height(OUTPUT_HEIGHT)
        self._scroll.add_css_class("at-output")
        self._colorizer = OutputColorizer()
        self._colored_text = ""
        self._colored_markup = ""
        self._probes = {kind: _probe(*classes) for kind, classes in _KIND_CLASSES.items()}
        self._copy_output = CardButton(
            ButtonKind.ICON, icon=icons.COPY, name="run-output-copy", on_click=self._on_copy_output
        )
        self._copy_output.set_halign(Gtk.Align.END)
        self._copy_output.set_valign(Gtk.Align.START)
        margins(self._copy_output, 4, 4, 14, 4)
        self._output_box = Gtk.Overlay()
        self._output_box.set_child(self._scroll)
        self._output_box.add_overlay(self._copy_output)
        self._output_box.set_vexpand(fills_height)
        self._failure_title = label("", "at-body", "at-strong", "at-critical", wrap=True)
        self._failure_text = label("", "at-body", wrap=True)
        self._failure_detail = Gtk.Label(xalign=0.0, selectable=True, wrap=True)
        self._failure_detail.set_wrap_mode(Pango.WrapMode.WORD_CHAR)
        self._failure_detail.add_css_class("at-mono")
        self._failure_detail.set_hexpand(True)
        unselect_on_blur(self._failure_detail)
        self._copy_failure = CardButton(
            ButtonKind.ICON, icon=icons.COPY, name="run-failure-copy", on_click=self._on_copy_failure
        )
        self._copy_failure.set_valign(Gtk.Align.START)
        self._failure_detail_line = spaced(hbox(4, self._failure_detail, self._copy_failure), EDITOR_MARGIN)
        self._failure = spaced(
            vbox(2, self._failure_title, self._failure_text, self._failure_detail_line), EDITOR_MARGIN
        )
        self._failure.set_name("run-failure")
        for child in (steps, self._toggle, self._output_box, self._failure):
            self.append(child)
        self._watch()

    def show_run(self, run: RunViewModel) -> None:
        """Another run (a new clean or setup in the same window)."""
        if run is self._run:
            return
        self._run = run
        self._binder.release()
        self._watch()

    def _watch(self) -> None:
        run = self._run
        binder = self._binder
        binder.watch(run, "rows", lambda: fill(self._rows, [step_row(item) for item in run.rows]))
        binder.watch(run, ("has_output", "output_shown", "output_toggle_text"), self._show_output_box)
        binder.watch(run, "output", self._show_output)
        binder.watch(
            run, ("failure_title", "has_failure", "failure_text", "failure_detail", "has_failure_detail"), self._fail
        )
        binder.watch(run, ("copy_output_tip", "copy_error_tip"), self._copy_tips)

    def _toggle_output(self) -> None:
        self._run.toggle_output()

    def _show_output_box(self) -> None:
        run = self._run
        self._toggle.set_text(run.output_toggle_text)
        self._toggle.set_visible(run.has_output)
        self._output_box.set_visible(run.output_shown and run.has_output)

    def _copy_tips(self) -> None:
        self._copy_output.set_tooltip_text(self._run.copy_output_tip)
        self._copy_failure.set_tooltip_text(self._run.copy_error_tip)

    def _on_copy_output(self) -> None:
        _copy(self._copy_output, self._run.output)

    def _on_copy_failure(self) -> None:
        _copy(self._copy_failure, self._run.failure_detail)

    def _markup(self, text: str) -> str:
        """The output as Pango markup, a colour per kind of line. The lines that ended are coloured once and kept (the
        output only grows while a step runs); the last one, which may still grow, is coloured anew each time."""
        if not text.startswith(self._colored_text):
            self._colorizer.reset()
            self._colored_text = ""
            self._colored_markup = ""
        *ended, partial = text[len(self._colored_text) :].split("\n")
        for line in ended:
            self._colored_markup += self._line_markup(self._colorizer.next(line)) + "\n"
        self._colored_text = text[: len(text) - len(partial)]
        if not partial:
            return self._colored_markup.removesuffix("\n")
        return self._colored_markup + self._line_markup(self._colorizer.peek(partial))

    def _line_markup(self, spans: tuple[OutputSpan, ...]) -> str:
        parts: list[str] = []
        for span in spans:
            escaped = GLib.markup_escape_text(span.text)
            probe = self._probes.get(span.kind)
            if probe is None:
                parts.append(escaped)
                continue
            color = probe.get_color()
            red, green, blue = (round(channel * 255) for channel in (color.red, color.green, color.blue))
            parts.append(f'<span foreground="#{red:02x}{green:02x}{blue:02x}">{escaped}</span>')
        return "".join(parts)

    def _show_output(self) -> None:
        self._output.set_markup(self._markup(self._run.output))

        def to_end() -> bool:
            # New output keeps its last line in sight, as a terminal does.
            adjustment = self._scroll.get_vadjustment()
            adjustment.set_value(adjustment.get_upper() - adjustment.get_page_size())
            return GLib.SOURCE_REMOVE

        GLib.idle_add(to_end)

    def _fail(self) -> None:
        run = self._run
        self._failure.set_visible(run.has_failure)
        self._failure_title.set_label(run.failure_title or "")
        self._failure_text.set_label(run.failure_text)
        self._failure_text.set_visible(bool(run.failure_text))
        self._failure_detail.set_label(run.failure_detail)
        self._failure_detail.set_visible(run.has_failure_detail)


def _probe(*classes: str) -> Gtk.Label:
    """A label never shown, styled as an output kind: its colour is the theme's for that kind."""
    probe = label("", *classes)
    probe.set_visible(False)
    return probe


def _copy(button: CardButton, text: str) -> None:
    """The text to the clipboard; the button shows a tick (a warning when there is no display) for a moment."""
    display = Gdk.Display.get_default()
    if display is not None:
        display.get_clipboard().set(text)
    button.set_icon(icons.CHECK if display is not None else icons.WARNING)

    def back() -> bool:
        button.set_icon(icons.COPY)
        return GLib.SOURCE_REMOVE

    GLib.timeout_add(COPIED_FOR_MS, back)
