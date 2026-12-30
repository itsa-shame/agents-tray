"""The Add subscription window's pages (the Windows client's AddSubscriptionView.xaml; docs/remote-agents/ui.md): the
machine step's radios, the agent's install, and the subscription's forms — another folder, the sign-in. Each page binds
to the window's view model through the binder it is given and is shown by the window's stack.
"""

from __future__ import annotations

from gi.repository import Gtk

from agents_toolkit.presentation.settings.editors import SeedChoice
from agents_toolkit.presentation.subscriptions.models import MachineOption, MethodOption
from agents_toolkit.presentation.subscriptions.view_model import AddSubscriptionViewModel
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.machines.form import mono, wrapped
from agents_toolkit.ui.settings.browser_section import BrowserSection
from agents_toolkit.ui.settings.controls import (
    Binder,
    Check,
    OptionRow,
    RadioGroup,
    TextField,
    check_button,
    on_activate,
    text_box,
)
from agents_toolkit.ui.settings.layout import EDITOR_MARGIN, FIELD_LABEL_MARGIN, spaced
from agents_toolkit.ui.subscriptions.folder_extras import FolderExtras
from agents_toolkit.ui.widgets import fill, label, vbox

_NAME_MAX_LENGTH = 32


class MachinePage(Gtk.Box):
    """The help, then a radio per machine (`add-subscription-machine:<id>`, `add-subscription-new-server`) with what it
    has of the agent under it; a server that is not connected is greyed."""

    def __init__(self, model: AddSubscriptionViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL, spacing=8)
        self._model = model
        self._binder = binder
        self._rows_binder = binder.child()
        self._help = wrapped("at-body", expand=True)
        self._rows = vbox(0)
        self.append(self._help)
        self.append(self._rows)
        binder.watch(model, "machine_step_help", lambda: self._help.set_label(model.machine_step_help))
        binder.watch(model, "machine_options", self._show_rows)

    def _show_rows(self) -> None:
        self._rows_binder.release()
        group = RadioGroup()
        fill(self._rows, [self._row(option, group) for option in self._model.machine_options])

    def _row(self, option: MachineOption, group: RadioGroup) -> Gtk.Widget:
        row = OptionRow(option.id)
        row.show(option.text, option.detail)
        Check(row.button, lambda: option.is_checked, lambda: self._model.choose_machine(option.value), group)
        row.button.set_sensitive(option.is_enabled)
        return tag_model(row.button, option)


class InstallPage(Gtk.Box):
    """What is missing where, the methods (`add-subscription-method:<Method>`), the command the picked one runs."""

    def __init__(self, model: AddSubscriptionViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL, spacing=8)
        self._model = model
        self._intro = wrapped("at-body", name="add-subscription-install-intro", expand=True)
        self._field = label("", "at-body")
        self._methods = vbox(0)
        self._help = mono("add-subscription-install-help", wrap=True)
        for widget in (self._intro, self._field, self._methods, self._help):
            self.append(widget)
        binder.watch(model, "install_intro", lambda: self._intro.set_label(model.install_intro))
        binder.watch(model, "t", lambda: self._field.set_label(model.t.install_field))
        binder.watch(model, "method_options", self._show_methods)
        binder.watch(model, "install_help", self._show_help)

    def _show_methods(self) -> None:
        group = RadioGroup()
        fill(self._methods, [self._row(option, group) for option in self._model.method_options])

    def _row(self, option: MethodOption, group: RadioGroup) -> Gtk.Widget:
        row = OptionRow(option.id)
        row.show(option.text)
        Check(row.button, lambda: option.is_checked, lambda: self._model.choose_method(option.method), group)
        return tag_model(row.button, option)

    def _show_help(self) -> None:
        self._help.set_label(self._model.install_help)
        self._help.set_visible(bool(self._model.install_help))


class SubscriptionPage(Gtk.Box):
    """Another folder's form, the main subscription's sign-in with its result, or (after a subscription added on this
    computer) its browser profile."""

    def __init__(self, model: AddSubscriptionViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL, spacing=0)
        self._model = model
        self._seed_binder = binder.child()
        self._folder_form = self._build_folder_form(binder)
        self._sign_in_intro = wrapped("at-body", name="add-subscription-sign-in-intro", expand=True)
        self._signed_in = wrapped("at-body", "at-strong", "at-success", name="add-subscription-signed-in", expand=True)
        # The name the main subscription gets in the tray; empty keeps the one it has.
        self._sign_in_name_label = spaced(label("", "at-body"), FIELD_LABEL_MARGIN)
        self._sign_in_name = text_box("add-subscription-sign-in-name", _NAME_MAX_LENGTH)
        self._sign_in_name.set_placeholder_text(model.sign_in_name_hint)
        self._sign_in_name_help = wrapped("at-caption", expand=True)
        self._sign_in_error = wrapped("at-body", "at-critical", name="add-subscription-sign-in-name-error", expand=True)
        sign_in_name = TextField(self._sign_in_name, lambda: model.sign_in_name, self._put_sign_in_name)
        on_activate(self._sign_in_name, model.sign_in)
        self._sign_in_form = vbox(
            0,
            self._sign_in_name_label,
            self._sign_in_name,
            spaced(self._sign_in_name_help, EDITOR_MARGIN),
            spaced(self._sign_in_error, EDITOR_MARGIN),
        )
        self._sign_in = vbox(8, self._sign_in_intro, self._sign_in_form, self._signed_in)
        # After a subscription added on this computer: its browser profile (Done saves it, closing skips it).
        self._browser_intro = wrapped("at-body", name="add-subscription-browser-intro", expand=True)
        self._browser_section = BrowserSection(
            "add-subscription",
            lambda: model.browser_options,
            lambda: model.selected_browser_option,
            model.choose_browser_profile,
            None,
            model.new_browser_profile,
        )
        self._browser = vbox(8, self._browser_intro, self._browser_section.widget)
        self._browser.set_name("add-subscription-browser")
        self._browser_section.widget.set_name("add-subscription-browser-profile-row")
        for widget in (self._folder_form, self._sign_in, self._browser):
            self.append(widget)
        binder.watch(model, ("show_folder_form", "show_sign_in", "show_browser_form"), self._show_form)
        binder.watch(model, "browser_options", self._browser_section.refresh_options)
        binder.watch(
            model,
            (
                "t",
                "browser_intro",
                "browser_help",
                "selected_browser_option",
                "has_no_browsers",
                "can_create_browser_profile",
            ),
            self._show_browser,
        )
        binder.watch(model, "t", self._show_texts)
        binder.watch(model, "sign_in_intro", lambda: self._sign_in_intro.set_label(model.sign_in_intro))
        binder.watch(model, ("signed_in", "done_text"), self._show_done)
        binder.watch(model, "sign_in_name", sign_in_name.refresh)
        binder.watch(model, ("can_sign_in", "sign_in_error", "has_sign_in_error", "t"), self._show_sign_in_name)

    def focus_first(self) -> None:
        """The caret in the folder form's name box."""
        if self._folder_name.get_mapped():
            self._folder_name.grab_focus()

    def _build_folder_form(self, binder: Binder) -> Gtk.Widget:
        editor = self._model.folder
        self._folder_help = wrapped("at-caption", expand=True)
        self._folder_warning = wrapped("at-body", "at-caution", name="add-subscription-folder-warning", expand=True)
        self._folder_name_label = spaced(label("", "at-body"), FIELD_LABEL_MARGIN)
        self._folder_name = text_box("add-subscription-folder-name", _NAME_MAX_LENGTH)
        self._copy_label = spaced(label("", "at-body"), FIELD_LABEL_MARGIN)
        self._choices = vbox(0)
        self._nothing = wrapped("at-caption", expand=True)
        self._folder_error = wrapped("at-body", "at-critical", name="add-subscription-folder-error", expand=True)
        self._folder_extras = FolderExtras(editor, binder, "add-subscription")
        name_field = TextField(self._folder_name, lambda: editor.name, self._put_folder_name)
        on_activate(self._folder_name, self._model.add)
        binder.watch(editor, ("help", "warning", "has_warning", "copy_field", "nothing_text"), self._show_folder_texts)
        binder.watch(editor, "name", name_field.refresh)
        binder.watch(editor, "choices", self._rebuild_choices)
        binder.watch(editor, ("has_choices", "has_no_choices"), self._show_choices)
        binder.watch(editor, ("error", "has_error"), self._show_folder_error)
        return vbox(
            0,
            self._folder_help,
            spaced(self._folder_warning, EDITOR_MARGIN),
            self._folder_name_label,
            self._folder_name,
            self._copy_label,
            self._choices,
            spaced(self._nothing, FIELD_LABEL_MARGIN),
            self._folder_extras.widget,
            spaced(self._folder_error, EDITOR_MARGIN),
        )

    def _show_form(self) -> None:
        model = self._model
        self._folder_form.set_visible(model.show_folder_form)
        self._sign_in.set_visible(model.show_sign_in)
        self._browser.set_visible(model.show_browser_form)

    def _show_browser(self) -> None:
        model = self._model
        self._browser_intro.set_label(model.browser_intro)
        self._browser_section.set_texts(model.t)
        self._browser_section.refresh_options()
        self._browser_section.set_help(model.browser_help)
        self._browser_section.set_state(no_browsers=model.has_no_browsers, can_create=model.can_create_browser_profile)

    def _show_texts(self) -> None:
        self._folder_name_label.set_label(self._model.t.add_name)
        self._folder_extras.set_texts(self._model.t)

    def _show_done(self) -> None:
        self._signed_in.set_label(self._model.done_text)
        self._signed_in.set_visible(self._model.signed_in)

    def _put_sign_in_name(self, text: str) -> None:
        self._model.sign_in_name = text

    def _show_sign_in_name(self) -> None:
        model = self._model
        self._sign_in_form.set_visible(model.can_sign_in)
        self._sign_in_name_label.set_label(model.t.add_name)
        self._sign_in_name_help.set_label(model.t.sign_in_name_help)
        self._sign_in_error.set_label(model.sign_in_error or "")
        self._sign_in_error.set_visible(model.has_sign_in_error)

    def _put_folder_name(self, text: str) -> None:
        self._model.folder.name = text

    def _show_folder_texts(self) -> None:
        editor = self._model.folder
        self._folder_help.set_label(editor.help)
        self._folder_warning.set_label(editor.warning)
        self._folder_warning.set_visible(editor.has_warning)
        self._copy_label.set_label(editor.copy_field)
        self._nothing.set_label(editor.nothing_text)

    def _show_choices(self) -> None:
        self._copy_label.set_visible(self._model.folder.has_choices)
        self._nothing.set_visible(self._model.folder.has_no_choices)

    def _show_folder_error(self) -> None:
        editor = self._model.folder
        self._folder_error.set_label(editor.error or "")
        self._folder_error.set_visible(editor.has_error)

    def _rebuild_choices(self) -> None:
        self._seed_binder.release()
        fill(self._choices, [self._choice(choice) for choice in self._model.folder.choices])

    def _choice(self, choice: SeedChoice) -> Gtk.Widget:
        """A check box per item to copy from the master (skills and rules checked at first)."""
        button = check_button(f"seed:{choice.item.key}", choice.text)
        check = Check(button, lambda: choice.is_checked, choice.toggle)
        self._seed_binder.watch(choice, "is_checked", check.refresh)
        return tag_model(button, choice)
