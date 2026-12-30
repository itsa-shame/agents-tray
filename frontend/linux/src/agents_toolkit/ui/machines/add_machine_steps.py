"""The first three steps of the Add machine window (the Windows client's Components/Machines/AddMachineView.xaml, its
server, host key and access parts; AddMachineViewModel): the server and its login, the host key to compare, the name,
the key the agents' account gets, the agents and decision 22's note. The check and install steps are in
add_machine_check.py; the window's frame in add_machine_view.py.

The password box is the view's own (a Gtk.PasswordEntry without its peek icon, docs/remote-agents/ui.md U6): the view
model reads it at the probe's call and clears it afterwards and when the window closes; it is never bound to the model.
"""

from __future__ import annotations

from gi.repository import Gtk

from agents_toolkit.presentation.machines.add_machine_view_model import AddMachineViewModel
from agents_toolkit.presentation.machines.models import AgentChoice
from agents_toolkit.protocol.models import SetupAuth
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind, CardButton
from agents_toolkit.ui.machines.form import PORT_WIDTH, field_label, form_grid, mono, wrapped
from agents_toolkit.ui.settings.controls import (
    Binder,
    Check,
    OptionRow,
    RadioGroup,
    Select,
    TextField,
    check_button,
    enum_id,
    focus_soon,
    text_box,
)
from agents_toolkit.ui.settings.layout import ADD_PICKER_LIST_CHARS, FORM_BUTTON_SPACING
from agents_toolkit.ui.widgets import fill, hbox, vbox

MACHINE_NAME_MAX_LENGTH = 40
STEP_SPACING = 8


def _bound_box(binder: Binder, name: str, model: AddMachineViewModel, prop: str) -> Gtk.Entry:
    """A text box bound two ways to the view model's `prop` (Address, Port, Login, Key file, Name)."""
    entry = text_box(name)

    def put(text: str) -> None:
        setattr(model, prop, text)

    field = TextField(entry, lambda: str(getattr(model, prop)), put)
    binder.watch(model, prop, field.refresh)
    return entry


def _join_auth(model: AddMachineViewModel, auth: SetupAuth, row: OptionRow, group: RadioGroup) -> None:
    """A sign-in method's radio (`add-machine-auth:<SetupAuth>`)."""
    Check(row.button, lambda: model.auth == auth, lambda: model.choose_auth(auth), group)


class ServerStep(Gtk.Grid):
    """Address, port, login, how it signs in (a password, a key file, as in the SSH configuration), the password."""

    def __init__(self, model: AddMachineViewModel, binder: Binder) -> None:
        super().__init__(row_spacing=6, column_spacing=12)
        self._model = model
        self._labels = tuple(field_label() for _ in range(3))
        self.address = _bound_box(binder, "add-machine-address", model, "address")
        port = _bound_box(binder, "add-machine-port", model, "port_text")
        port.set_hexpand(False)
        port.set_size_request(PORT_WIDTH, -1)
        port.set_halign(Gtk.Align.START)
        login = _bound_box(binder, "add-machine-login", model, "login")
        self._login_help = wrapped("at-caption", expand=True)
        self._auth_label = field_label(top=True)
        self._auths = {auth: OptionRow(f"add-machine-auth:{enum_id(auth)}") for auth in SetupAuth}
        group = RadioGroup()
        for auth, row in self._auths.items():
            _join_auth(model, auth, row, group)
        self._key_label = field_label()
        key_file = _bound_box(binder, "add-machine-key-file", model, "key_file")
        self._browse = CardButton(ButtonKind.STANDARD, name="add-machine-browse", on_click=model.browse_key)
        self._key_row = hbox(FORM_BUTTON_SPACING, key_file, self._browse)
        self._password_label = field_label()
        self._password_label.set_name("add-machine-password-label")
        self.password = Gtk.PasswordEntry(show_peek_icon=False)
        self.password.set_name("add-machine-password")
        self.password.add_css_class("at-field")
        self.password.set_hexpand(True)
        self._password_help = wrapped("at-caption", expand=True)
        self._again = wrapped("at-body", "at-caution", name="add-machine-password-again", expand=True)
        rows: tuple[tuple[Gtk.Widget | None, Gtk.Widget], ...] = (
            (self._labels[0], self.address),
            (self._labels[1], port),
            (self._labels[2], login),
            (None, self._login_help),
            (self._auth_label, vbox(0, *(row.button for row in self._auths.values()))),
            (self._key_label, self._key_row),
            (self._password_label, self.password),
            (None, self._password_help),
            (None, self._again),
        )
        for index, (caption, control) in enumerate(rows):
            if caption is not None:
                self.attach(caption, 0, index, 1, 1)
            self.attach(control, 1, index, 1, 1)
        model.attach_password(self.password.get_text, lambda: self.password.set_text(""))
        binder.watch(model, "t", self._texts)
        binder.watch(model, ("auth", "is_key_file_auth"), self._show_auth)
        binder.watch(model, "auth", group.refresh)
        binder.watch(model, "password_label", lambda: self._password_label.set_label(model.password_label))
        binder.watch(model, "password_again", lambda: self._again.set_visible(model.password_again))

    def focus_first(self) -> None:
        focus_soon(self.address)

    def _texts(self) -> None:
        t = self._model.t
        for caption, text in zip(self._labels, (t.address_field, t.port_field, t.login_field), strict=True):
            caption.set_label(text)
        self.address.set_placeholder_text(t.address_hint)
        self._login_help.set_label(t.login_help)
        self._auth_label.set_label(t.auth_field)
        names = {SetupAuth.PASSWORD: t.auth_password, SetupAuth.KEY_FILE: t.auth_key_file}
        for auth, row in self._auths.items():
            row.show(names.get(auth, t.auth_ssh_config))
        self._key_label.set_label(t.key_file_field)
        self._browse.set_text(t.browse)
        self._password_help.set_label(t.password_help)
        self._again.set_label(t.retry_needs_password)

    def _show_auth(self) -> None:
        key_file = self._model.is_key_file_auth
        self._key_label.set_visible(key_file)
        self._key_row.set_visible(key_file)


class HostKeyStep(Gtk.Box):
    """The host key as the server presents it: its type and fingerprint, to compare with the server's own."""

    def __init__(self, model: AddMachineViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL, spacing=STEP_SPACING)
        self._model = model
        self._text = wrapped("at-body")
        self._type_label = field_label()
        self._fingerprint_label = field_label()
        self._type = wrapped("at-body", name="add-machine-key-type", expand=True)
        self._fingerprint = mono("add-machine-fingerprint", wrap=True)
        grid = form_grid()
        grid.attach(self._type_label, 0, 0, 1, 1)
        grid.attach(self._type, 1, 0, 1, 1)
        grid.attach(self._fingerprint_label, 0, 1, 1, 1)
        grid.attach(self._fingerprint, 1, 1, 1, 1)
        self._trusted = wrapped("at-body", "at-success", name="add-machine-key-trusted")
        self._moved = wrapped("at-body", "at-caution", name="add-machine-key-moved")
        for child in (self._text, grid, self._trusted, self._moved):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(model, ("host_key_type", "fingerprint"), self._show_key)
        binder.watch(model, ("host_key_trusted", "host_key_untrusted", "host_key_moved"), self._show_trust)

    def _texts(self) -> None:
        t = self._model.t
        self._text.set_label(t.host_key_text)
        self._type_label.set_label(t.host_key_type_field)
        self._fingerprint_label.set_label(t.fingerprint_field)
        self._trusted.set_label(t.host_key_trusted)
        self._moved.set_label(t.host_key_moved)

    def _show_key(self) -> None:
        self._type.set_label(self._model.host_key_type)
        self._fingerprint.set_label(self._model.fingerprint)

    def _show_trust(self) -> None:
        model = self._model
        self._text.set_visible(model.host_key_untrusted)
        self._trusted.set_visible(model.host_key_trusted)
        self._moved.set_visible(model.host_key_moved)


class AccessStep(Gtk.Grid):
    """The server's name in the tray, the key the agents' account gets (or a new pair), the agents, decision 22's
    note."""

    def __init__(self, model: AddMachineViewModel, binder: Binder) -> None:
        super().__init__(row_spacing=6, column_spacing=12)
        self._model = model
        self._name_label = field_label()
        name = _bound_box(binder, "add-machine-name", model, "name")
        name.set_max_length(MACHINE_NAME_MAX_LENGTH)
        self._key_label = field_label()
        self._key = Select(
            lambda: model.key_options,
            lambda: model.selected_key,
            model.choose_key,
            name="add-machine-key",
            list_chars=ADD_PICKER_LIST_CHARS,
        )
        self._new_key = CardButton(ButtonKind.STANDARD, name="add-machine-new-key", on_click=model.new_key)
        self._key_help = wrapped("at-caption", expand=True)
        self._no_keys = wrapped("at-body", "at-caution", name="add-machine-no-keys", expand=True)
        self._agents_label = field_label(top=True)
        self._agents = vbox(0)
        self._required = wrapped("at-caption", name="add-machine-required-agent", expand=True)
        self._required.set_visible(model.is_embedded)
        self._note = wrapped("at-body")
        note_box = vbox(0, self._note)
        note_box.add_css_class("at-note-box")
        note_box.set_name("add-machine-note")
        note_box.set_margin_top(6)
        self._rights_label = field_label(top=True)
        self._sudo = check_button("add-machine-agents-sudo")
        sudo = Check(self._sudo, lambda: model.agents_sudo, model.toggle_agents_sudo)
        self._sudo_help = wrapped("at-caption", expand=True)
        rows: tuple[tuple[Gtk.Widget | None, Gtk.Widget], ...] = (
            (self._name_label, name),
            (self._key_label, hbox(FORM_BUTTON_SPACING, self._key.widget, self._new_key)),
            (None, self._key_help),
            (None, self._no_keys),
            (self._agents_label, vbox(0, self._agents, self._required, note_box)),
            (self._rights_label, vbox(0, self._sudo, self._sudo_help)),
        )
        for index, (caption, control) in enumerate(rows):
            if caption is not None:
                self.attach(caption, 0, index, 1, 1)
            self.attach(control, 1, index, 1, 1)
        binder.watch(model, "t", self._texts)
        binder.watch(model, ("key_options", "selected_key"), self._key.refresh)
        binder.watch(model, "has_no_keys", lambda: self._no_keys.set_visible(model.has_no_keys))
        binder.watch(model, "agent_choices", self._show_agents)
        binder.watch(model, "agents_sudo", sudo.refresh)
        binder.watch(model, "required_agent_note", lambda: self._required.set_label(model.required_agent_note))

    def _texts(self) -> None:
        t = self._model.t
        self._name_label.set_label(t.machine_name_field)
        self._key_label.set_label(t.public_key_field)
        self._new_key.set_text(t.new_key_pair)
        self._key_help.set_label(t.public_key_help)
        self._no_keys.set_label(t.no_public_keys)
        self._agents_label.set_label(t.agents_to_install_field)
        self._note.set_label(t.agents_note)
        self._rights_label.set_label(t.agents_rights_field)
        self._sudo.set_label(t.agents_sudo)
        self._sudo_help.set_label(t.agents_sudo_help)

    def _show_agents(self) -> None:
        fill(self._agents, [self._agent(choice) for choice in self._model.agent_choices])

    def _agent(self, choice: AgentChoice) -> Gtk.Widget:
        """A check box per agent (`add-machine-agent:<Agent>`), ticked when it will be installed."""
        model = self._model
        button = check_button(choice.id, choice.name)
        Check(button, lambda: choice.is_checked, lambda: model.toggle_agent(choice.agent))
        # The agent the Add subscription window is for stays ticked (AddMachineEmbedding).
        button.set_sensitive(choice.is_enabled)
        return tag_model(button, choice)
