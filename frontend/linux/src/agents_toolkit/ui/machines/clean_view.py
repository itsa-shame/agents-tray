"""Cleaning a server (decision 21; the Windows client's Components/Machines/CleanMachineView.xaml and
CleanWindowView.xaml; CleanMachineViewModel): what goes, then "Also remove:" with three check boxes ticked by default
and what unticking keeps, the danger button that names the server; once started, the run's result above its steps
(U21: the output under them can push the end out of sight), the packages kept because something else needs them,
Cancel while it runs. The Clean window shows it with Close at the bottom (`close` given); Add machine's "Clean first"
shows it in its check step (`close` None: no buttons of its own).
"""

from __future__ import annotations

from collections.abc import Callable

from gi.repository import Gtk

from agents_toolkit.presentation.machines.clean_view_model import CleanMachineViewModel
from agents_toolkit.ui.controls import ButtonKind, CardButton
from agents_toolkit.ui.machines.form import RUN_RESULT_MARGIN, footer, footer_button, page_scroll, wrapped
from agents_toolkit.ui.machines.run_steps import RunStepsView
from agents_toolkit.ui.machines.style import install_styles
from agents_toolkit.ui.settings.controls import Binder, Check, check_button
from agents_toolkit.ui.settings.layout import EDITOR_MARGIN, FIELD_LABEL_MARGIN, FORM_BUTTONS_MARGIN, spaced
from agents_toolkit.ui.theme import Theme
from agents_toolkit.ui.widgets import label, vbox

CLEAN_WINDOW_SIZE = (600, 560)
"""The Clean window: the choices, then the run's steps and output (CleanWindowView.WindowSize)."""


class CleanView(Gtk.Box):
    def __init__(
        self,
        theme: Theme,
        model: CleanMachineViewModel,
        binder: Binder,
        close: Callable[[], None] | None = None,
    ) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        install_styles()
        self.theme = theme
        self.model = model
        self._binder = binder.child()
        self._intro = wrapped("at-body", name="clean-intro")
        content = vbox(0, self._intro, self._build_choices(), self._build_run())
        self._close: CardButton | None = None
        if close is None:
            self.append(content)
        else:
            self._close = footer_button(ButtonKind.STANDARD, close, "clean-close")
            scroll = page_scroll(content)
            self.append(scroll)
            self.append(footer(None, self._close))
        self._watch()

    def release(self) -> None:
        """Lets go of the view model's watchers (the window closed, or Add machine dropped this clean)."""
        self._binder.release()

    def _build_choices(self) -> Gtk.Widget:
        model = self.model
        self._data_field = spaced(label("", "at-body"), FIELD_LABEL_MARGIN)
        self._sign_ins = check_button("clean-sign-ins")
        self._transcripts = check_button("clean-transcripts")
        self._projects = check_button("clean-projects")
        self._checks = (
            Check(self._sign_ins, lambda: model.sign_ins, model.toggle_sign_ins),
            Check(self._transcripts, lambda: model.transcripts, model.toggle_transcripts),
            Check(self._projects, lambda: model.projects, model.toggle_projects),
        )
        self._all_note = spaced(wrapped("at-body", name="clean-all-note"), EDITOR_MARGIN)
        self._keep_note = spaced(wrapped("at-body", "at-caution", name="clean-keep-note"), EDITOR_MARGIN)
        self._confirm = CardButton(ButtonKind.DANGER, name="clean-confirm", on_click=model.clean)
        self._confirm.set_halign(Gtk.Align.START)
        spaced(self._confirm, FORM_BUTTONS_MARGIN)
        self._choosing = vbox(
            0,
            self._data_field,
            self._sign_ins,
            self._transcripts,
            self._projects,
            self._all_note,
            self._keep_note,
            self._confirm,
        )
        return self._choosing

    def _build_run(self) -> Gtk.Widget:
        model = self.model
        self._result = spaced(wrapped("at-body", "at-success", name="clean-result"), RUN_RESULT_MARGIN)
        self._kept = spaced(wrapped("at-body", name="clean-kept"), RUN_RESULT_MARGIN)
        self._steps = RunStepsView(self._binder, model.run, fills_height=True)
        self._cancel = CardButton(ButtonKind.STANDARD, name="clean-cancel-run", on_click=model.cancel_run)
        self._cancel.set_halign(Gtk.Align.START)
        spaced(self._cancel, FORM_BUTTONS_MARGIN)
        self._running = spaced(vbox(0, self._result, self._kept, self._steps, self._cancel), EDITOR_MARGIN)
        return self._running

    def _watch(self) -> None:
        model = self.model
        binder = self._binder
        binder.watch(model, ("t", "intro", "button_text"), self._texts)
        binder.watch(model, ("sign_ins", "transcripts", "projects"), self._show_checks)
        binder.watch(model, ("removes_account", "keeps_some"), self._show_notes)
        binder.watch(model, "is_choosing", self._show_phase)
        binder.watch(model, ("result_text", "has_result", "kept_text", "has_kept"), self._show_result)
        binder.watch(model.run, ("is_running", "can_cancel"), self._show_buttons)

    def _texts(self) -> None:
        model = self.model
        t = model.t
        self._intro.set_label(model.intro)
        self._data_field.set_label(t.clean_data_field)
        self._sign_ins.set_label(t.clean_sign_ins)
        self._transcripts.set_label(t.clean_transcripts)
        self._projects.set_label(t.clean_projects)
        self._all_note.set_label(t.clean_all_note)
        self._keep_note.set_label(t.clean_keep_note)
        self._confirm.set_text(model.button_text)
        self._cancel.set_text(t.cancel)
        self._show_buttons()

    def _show_checks(self) -> None:
        for check in self._checks:
            check.refresh()

    def _show_notes(self) -> None:
        self._all_note.set_visible(self.model.removes_account)
        self._keep_note.set_visible(self.model.keeps_some)

    def _show_phase(self) -> None:
        choosing = self.model.is_choosing
        self._choosing.set_visible(choosing)
        self._running.set_visible(not choosing)
        self._show_buttons()

    def _show_result(self) -> None:
        model = self.model
        self._result.set_label(model.result_text)
        self._result.set_visible(model.has_result)
        self._kept.set_label(model.kept_text)
        self._kept.set_visible(model.has_kept)

    def _show_buttons(self) -> None:
        model = self.model
        run = model.run
        self._cancel.set_visible(run.is_running)
        self._cancel.set_sensitive(run.can_cancel)
        if self._close is not None:
            # Cancel before the clean starts, Close afterwards; not while it runs (it goes on in the backend).
            self._close.set_text(model.t.cancel if model.is_choosing else model.t.close)
            self._close.set_sensitive(not run.is_running)
