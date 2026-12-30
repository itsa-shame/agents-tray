"""The Add machine window's shared state and core (the Windows client's
Components/Machines/ViewModels/AddMachineViewModel.cs, first part): the step and the step header, a call on its way,
the step's problem with its raw detail, Back, and what the steps ask of each other.

AddMachineViewModel (add_machine_view_model.py) is this class with the steps mixed in: add_machine_server.py (Server,
Host key), add_machine_access.py (Access), add_machine_check.py (Check) and add_machine_install.py (Install). The parts
share the fields declared here; a hook a part fills is declared here and raises until it does.
"""

from __future__ import annotations

from collections.abc import Callable

from agents_toolkit.domain import agents
from agents_toolkit.domain import machines as machine_rules
from agents_toolkit.presentation.machines.actions import MachinesActions
from agents_toolkit.presentation.machines.clean_view_model import CleanMachineViewModel
from agents_toolkit.presentation.machines.models import (
    AddMachineEmbedding,
    AddMachineStep,
    AddStepItem,
    AgentChoice,
    ProbeFinding,
)
from agents_toolkit.presentation.machines.run_view_model import RunViewModel
from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.presentation.settings.vm_support import NotifyingModel
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import AgentKind, Machine, PublicKeyFile, SetupAuth, SetupFailure

_ORDER = tuple(AddMachineStep)

_STEP_PAGES = {
    AddMachineStep.SERVER: "is_server_step",
    AddMachineStep.HOST_KEY: "is_host_key_step",
    AddMachineStep.ACCESS: "is_access_step",
    AddMachineStep.CHECK: "is_check_step",
    AddMachineStep.INSTALL: "is_install_step",
}

type Server = tuple[str, int, str]
"""An address, a port and a login as checked."""


class AddMachineBase(NotifyingModel):
    # Built by AddMachineViewModel.__init__.
    _actions: MachinesActions
    _texts: Texts
    run: RunViewModel
    _chosen: frozenset[AgentKind]
    _read_password: Callable[[], str]
    """The view's password box, read only when the probe's login is made (attach_password)."""
    _clear_password: Callable[[], None]
    _embedding: AddMachineEmbedding | None
    """The flow the steps run inside; None for the Add machine window of its own."""

    # The state, each value immutable and replaced whole (class-level values are the start).
    _step: AddMachineStep = AddMachineStep.SERVER
    _steps: tuple[AddStepItem, ...] = ()
    _is_busy: bool = False
    _busy_text: str = ""
    _error: str | None = None
    _error_detail: str = ""
    # Server and host key.
    _address: str = ""
    _port_text: str = "22"
    _login: str = ""
    _auth: SetupAuth = SetupAuth.PASSWORD
    _key_file: str = ""
    _password_again: bool = False
    _host_key_type: str = ""
    _fingerprint: str = ""
    _host_key_trusted: bool = False
    _host_key_moved: bool = False
    # Access.
    _name: str = ""
    _key_options: tuple[SelectOption[str], ...] = ()
    _keys: tuple[PublicKeyFile, ...] = ()
    _keys_read: bool = False
    _selected_key: str | None = None
    _agent_choices: tuple[AgentChoice, ...] = ()
    _agents_sudo: bool = False
    # Check.
    _findings: tuple[ProbeFinding, ...] = ()
    _refusal_text: str = ""
    _refusal_detail: str = ""
    _existing_text: str = ""
    _set_up_text: str = ""
    _session: str | None = None
    _set_up_allowed: bool = False
    _password_used: bool = False
    _clean: CleanMachineViewModel | None = None
    # Install.
    _succeeded: bool = False
    _done_text: str = ""
    _added: Machine | None = None

    @property
    def t(self) -> Texts:
        return self._texts

    @property
    def step(self) -> AddMachineStep:
        return self._step

    @property
    def steps(self) -> tuple[AddStepItem, ...]:
        return self._steps

    @property
    def is_server_step(self) -> bool:
        return self._step == AddMachineStep.SERVER

    @property
    def is_host_key_step(self) -> bool:
        return self._step == AddMachineStep.HOST_KEY

    @property
    def is_access_step(self) -> bool:
        return self._step == AddMachineStep.ACCESS

    @property
    def is_check_step(self) -> bool:
        return self._step == AddMachineStep.CHECK

    @property
    def is_install_step(self) -> bool:
        return self._step == AddMachineStep.INSTALL

    @property
    def is_busy(self) -> bool:
        """A call is on its way (the host key, the keys, the probe): its text shows and the buttons wait."""
        return self._is_busy

    @property
    def busy_text(self) -> str:
        return self._busy_text

    @property
    def error(self) -> str | None:
        """The current step's problem, worded with what to do; None for none."""
        return self._error

    @property
    def has_error(self) -> bool:
        return self._error is not None

    @property
    def error_detail(self) -> str:
        """The raw text behind `error` (ssh's or the server's words); never prose."""
        return self._error_detail

    @property
    def has_error_detail(self) -> bool:
        return len(self._error_detail) > 0

    @property
    def can_go_back(self) -> bool:
        """Back: to the step before; on the Server step only inside another flow (its step before)."""
        if self._is_busy or self._step == AddMachineStep.INSTALL:
            return False
        return self._step != AddMachineStep.SERVER or self.is_embedded

    @property
    def is_embedded(self) -> bool:
        """The steps run inside another flow (AddMachineEmbedding), which draws the step header."""
        return self._embedding is not None

    @property
    def shows_step_header(self) -> bool:
        return not self.is_embedded

    @property
    def can_check(self) -> bool:
        return not self._is_busy and self._selected_key is not None

    @property
    def can_set_up(self) -> bool:
        cleaning = self._clean is not None and self._clean.run.is_running
        return not self._is_busy and self._session is not None and self._set_up_allowed and not cleaning

    @property
    def is_password_auth(self) -> bool:
        return self._auth == SetupAuth.PASSWORD

    @property
    def is_key_file_auth(self) -> bool:
        return self._auth == SetupAuth.KEY_FILE

    @property
    def _chosen_agents(self) -> tuple[AgentKind, ...]:
        """The agents chosen, in the order the tray lists agents."""
        return tuple(agent for agent in agents.ALL if agent in self._chosen)

    def _set_step(self, step: AddMachineStep) -> None:
        if not self._set("step", step):
            return
        self._set_error(None, "")
        self._raise_steps()

    def _set_error(self, error: str | None, detail: str) -> None:
        if self._set("error", error):
            self.changed("has_error")
        if self._set("error_detail", detail):
            self.changed("has_error_detail")

    def _set_busy(self, value: bool) -> None:
        if self._set("is_busy", value):
            self._raise_buttons()

    def _busy(self, text: str) -> None:
        self._set("busy_text", text)
        self._set_busy(True)
        self._set_error(None, "")

    def _show_failure(self, failure: SetupFailure) -> None:
        """A call's problem: the reason worded, its detail apart."""
        self._set_error(self._texts.failure_text(failure.reason), failure.detail.strip())

    def _raise_steps(self) -> None:
        at = _ORDER.index(self._step)
        self._set(
            "steps",
            tuple(
                AddStepItem(step, self._step_title(step), index == at, index < at) for index, step in enumerate(_ORDER)
            ),
        )
        self.changed(*_STEP_PAGES.values())
        self._raise_buttons()

    def _raise_buttons(self) -> None:
        self.changed("can_go_back", "can_check", "can_set_up")

    def _step_title(self, step: AddMachineStep) -> str:
        texts = self._texts
        match step:
            case AddMachineStep.SERVER:
                return texts.step_server
            case AddMachineStep.HOST_KEY:
                return texts.step_host_key
            case AddMachineStep.ACCESS:
                return texts.step_access
            case AddMachineStep.CHECK:
                return texts.step_check
            case AddMachineStep.INSTALL:
                return texts.step_install

    def _checked_server(self) -> Server | None:
        """The address, port and login as checked; None (and the error shown) when one does not read."""
        texts = self._texts
        address = self._address.strip()
        if not machine_rules.is_address(address):
            self._set_error(texts.address_invalid, "")
            return None
        port_text = self._port_text.strip()
        port = int(port_text) if port_text.isascii() and port_text.isdigit() else 0
        if not machine_rules.is_port(port):
            self._set_error(texts.port_invalid, "")
            return None
        user = self._login.strip()
        if not machine_rules.is_user(user):
            self._set_error(texts.login_invalid, "")
            return None
        if self.is_key_file_auth and not self._key_file.strip():
            self._set_error(texts.key_file_missing, "")
            return None
        return address, port, user

    def _end_session(self) -> None:
        """The setup session of the last probe ends (its password forgotten in the backend)."""
        session = self._session
        if session is None:
            return
        self._session = None
        self._actions.end_session(session)

    def _enter_access(self) -> None:
        """The access step opens (add_machine_access.py)."""
        raise NotImplementedError

    async def _probe(self, server: Server, password: str) -> None:
        """The probe with the setup login (add_machine_check.py)."""
        raise NotImplementedError
