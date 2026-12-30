"""The Add subscription window's shared state and core (the Windows client's
Components/Subscriptions/ViewModels/AddSubscriptionViewModel.cs): the page and the step header along the path, the wait
or call on its way, the step's problem, Back and Close, and the hooks the parts fill.

AddSubscriptionViewModel (view_model.py) is this class with the parts mixed in: wizard_machine.py (the machine, a new
server's steps), wizard_install.py (the agent's install) and wizard_form.py (the subscription). A hook a part fills is
declared here and raises until it does.
"""

from __future__ import annotations

import enum
from collections.abc import Callable, Mapping
from types import MappingProxyType

from agents_toolkit.domain import agents
from agents_toolkit.events import Signal
from agents_toolkit.presentation.machines.add_machine_view_model import AddMachineViewModel
from agents_toolkit.presentation.machines.models import AddMachineEmbedding
from agents_toolkit.presentation.settings.editors import AddFolderEditor
from agents_toolkit.presentation.settings.install_picks import NO_INSTALL, InstallPick
from agents_toolkit.presentation.settings.vm_support import NotifyingModel
from agents_toolkit.presentation.subscriptions import wizard_machines
from agents_toolkit.presentation.subscriptions.actions import AddSubscriptionActions
from agents_toolkit.presentation.subscriptions.models import (
    NO_FACTS,
    AddSubscriptionStep,
    MachineFacts,
    MachineOption,
    MethodOption,
    SubscriptionForm,
    WizardStepItem,
)
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import (
    LOCAL_MACHINE_ID,
    AgentKind,
    InstallMethod,
    Machine,
    SwitchPlan,
    is_local_machine,
)


class Route(enum.Enum):
    """How the window gets from the machine to the subscription."""

    DIRECT = "direct"
    """The agent is there already."""
    INSTALL = "install"
    """The agent is installed first."""
    NEW_SERVER = "newServer"
    """A new server is set up first (with the agent)."""


_PATHS: Mapping[Route, tuple[AddSubscriptionStep, ...]] = MappingProxyType(
    {
        Route.NEW_SERVER: (
            AddSubscriptionStep.MACHINE,
            AddSubscriptionStep.SERVER,
            AddSubscriptionStep.HOST_KEY,
            AddSubscriptionStep.ACCESS,
            AddSubscriptionStep.CHECK,
            AddSubscriptionStep.INSTALL,
            AddSubscriptionStep.SUBSCRIPTION,
        ),
        Route.INSTALL: (AddSubscriptionStep.MACHINE, AddSubscriptionStep.AGENT, AddSubscriptionStep.SUBSCRIPTION),
        Route.DIRECT: (AddSubscriptionStep.MACHINE, AddSubscriptionStep.SUBSCRIPTION),
    }
)

_PAGES = ("is_machine_step", "is_agent_step", "is_server_steps", "is_subscription_step", "show_own_page")


class WizardBase(NotifyingModel):
    # Built by AddSubscriptionViewModel.__init__.
    agent: AgentKind
    _actions: AddSubscriptionActions
    _texts: Texts
    _new_server: Callable[[AddMachineEmbedding], AddMachineViewModel]
    close_requested: Signal
    folder: AddFolderEditor
    """Another Codex or Antigravity subscription's form: name and what its folder starts with."""

    # The state, each value immutable and replaced whole (class-level values are the start).
    _page: AddSubscriptionStep = AddSubscriptionStep.MACHINE
    _route: Route = Route.DIRECT
    _facts: MachineFacts = NO_FACTS
    _steps: tuple[WizardStepItem, ...] = ()
    _busy_text: str = ""
    _error: str | None = None
    _error_detail: str = ""
    # The machine step.
    _choice: str = LOCAL_MACHINE_ID
    _chosen_by_person: bool = False
    _machine_options: tuple[MachineOption, ...] = ()
    _server: AddMachineViewModel | None = None
    _set_up_machine: Machine | None = None
    _target: str | None = None
    # The agent's install.
    _methods: tuple[InstallMethod, ...] | None = None
    _method: InstallMethod | None = None
    _plans: Mapping[InstallMethod, SwitchPlan] = MappingProxyType({})
    _planning: frozenset[InstallMethod] = frozenset()
    _install_started: bool = False
    _pick: InstallPick = NO_INSTALL
    _method_options: tuple[MethodOption, ...] = ()
    _install_help: str = ""
    # The subscription.
    _form: SubscriptionForm = SubscriptionForm.WAITING
    _seeds_read: bool = False
    _signed_in: bool = False
    _sign_in_started: bool = False
    _sign_in_name: str = ""
    _sign_in_error: str | None = None

    @property
    def t(self) -> Texts:
        return self._texts

    @property
    def agent_name(self) -> str:
        return agents.display_name(self.agent)

    @property
    def title(self) -> str:
        """The window's title: "Add Codex subscription"."""
        return self._texts.add_subscription_for(self.agent)

    @property
    def step(self) -> AddSubscriptionStep:
        """The step shown: Add machine's own while its steps run."""
        if self._page == AddSubscriptionStep.SERVER and self._server is not None:
            return AddSubscriptionStep.of(self._server.step)
        return self._page

    @property
    def steps(self) -> tuple[WizardStepItem, ...]:
        return self._steps

    @property
    def is_machine_step(self) -> bool:
        return self._page == AddSubscriptionStep.MACHINE

    @property
    def is_agent_step(self) -> bool:
        return self._page == AddSubscriptionStep.AGENT

    @property
    def is_server_steps(self) -> bool:
        return self._page == AddSubscriptionStep.SERVER

    @property
    def is_subscription_step(self) -> bool:
        return self._page == AddSubscriptionStep.SUBSCRIPTION

    @property
    def show_own_page(self) -> bool:
        """The window's own pages and buttons: hidden while Add machine's view shows its steps and buttons."""
        return not self.is_server_steps

    @property
    def busy_text(self) -> str:
        """A wait or a call on its way: its text shows with a spinner; "" for none."""
        return self._busy_text

    @property
    def is_busy(self) -> bool:
        return len(self._busy_text) > 0

    @property
    def error(self) -> str | None:
        """The step's problem, worded; None for none."""
        return self._error

    @property
    def has_error(self) -> bool:
        return self._error is not None

    @property
    def error_detail(self) -> str:
        """The raw text behind `error` (the backend's words); never prose."""
        return self._error_detail

    @property
    def has_error_detail(self) -> bool:
        return len(self._error_detail) > 0

    @property
    def can_go_back(self) -> bool:
        """Back: from the install or the subscription to the machine (Add machine's steps have their own Back); not once
        the subscription is added (its browser profile's form)."""
        return (
            (self.is_agent_step or self.is_subscription_step)
            and not self.folder.busy
            and self._form != SubscriptionForm.BROWSER
        )

    @property
    def close_text(self) -> str:
        """The last button: Close once the sign-in was seen or on the browser profile's form, else Cancel."""
        return self._texts.close if self._signed_in or self._form == SubscriptionForm.BROWSER else self._texts.cancel

    @property
    def is_running(self) -> bool:
        """A new server's setup is running: Esc keeps the window, which also goes on in the backend if closed."""
        return self._server is not None and self._server.run.is_running

    def close(self) -> None:
        self.close_requested.emit()

    def _go_to(self, page: AddSubscriptionStep) -> None:
        self._page = page
        self._set_error(None, "")
        # A form belongs to its visit of the subscription step: the next one decides afresh.
        if page != AddSubscriptionStep.SUBSCRIPTION:
            self._set_form(SubscriptionForm.WAITING)
        if page == AddSubscriptionStep.MACHINE:
            self._show_machines()
        self.changed(*_PAGES)
        self._refresh()

    def _set_error(self, error: str | None, detail: str) -> None:
        if self._set("error", error):
            self.changed("has_error")
        if self._set("error_detail", detail):
            self.changed("has_error_detail")

    def _refresh(self) -> None:
        """The derived state: the header, the wait's text, the buttons."""
        self._set("steps", self._step_items())
        busy = self._install_busy_text() if self.is_agent_step else ""
        if self.is_subscription_step:
            busy = self._form_busy_text()
        if self._set("busy_text", busy):
            self.changed("is_busy")
        self.changed("step")
        self._raise_buttons()

    def _raise_buttons(self) -> None:
        self.changed("can_go_back", "can_next", "can_install", "can_add", "can_sign_in", "close_text")

    def _step_items(self) -> tuple[WizardStepItem, ...]:
        """The path's steps with the current one; on the machine step, the path the choice would take."""
        path = _PATHS[self._route_of(self._choice) if self.is_machine_step else self._route]
        current = self.step
        at = path.index(current) if current in path else 0
        return tuple(
            WizardStepItem(step, index + 1, self._step_title(step), index == at, index < at)
            for index, step in enumerate(path)
        )

    def _step_title(self, step: AddSubscriptionStep) -> str:
        t = self._texts
        match step:
            case AddSubscriptionStep.MACHINE:
                return t.step_machine
            case AddSubscriptionStep.AGENT:
                return t.format_with(t.step_agent, self.agent_name)
            case AddSubscriptionStep.SERVER:
                return t.step_server
            case AddSubscriptionStep.HOST_KEY:
                return t.step_host_key
            case AddSubscriptionStep.ACCESS:
                return t.step_access
            case AddSubscriptionStep.CHECK:
                return t.step_check
            case AddSubscriptionStep.INSTALL:
                return t.step_install
            case AddSubscriptionStep.SUBSCRIPTION:
                return t.step_subscription

    def _place(self, machine_id: str | None) -> str:
        """ "on this computer" or "on build box", for the texts that name where something happens."""
        if machine_id is None or is_local_machine(machine_id):
            return self._texts.on_this_computer
        return self._texts.format_with(self._texts.on_machine, self._server_name(machine_id))

    def _server_name(self, machine_id: str) -> str:
        """A server's name: as stored, or as its setup gave it while the machines do not list it yet."""
        found = wizard_machines.server(self._facts, machine_id)
        if found is not None:
            return found.name
        setup = self._set_up_machine
        return setup.name if setup is not None and setup.id == machine_id else machine_id

    def _set_form(self, form: SubscriptionForm) -> None:
        if self._set("form", form):
            self.changed(
                "show_folder_form", "show_sign_in", "show_browser_form", "show_add_button", "add_text", "close_text"
            )

    # The parts' hooks.

    def _route_of(self, value: str) -> Route:
        """The route the choice would take (wizard_machine.py)."""
        raise NotImplementedError

    def _show_machines(self) -> None:
        """The machine step's rows (wizard_machine.py)."""
        raise NotImplementedError

    def _enter_install(self) -> None:
        """The agent's install (wizard_install.py)."""
        raise NotImplementedError

    def _enter_subscription(self) -> None:
        """The subscription (wizard_form.py)."""
        raise NotImplementedError

    def _install_busy_text(self) -> str:
        """The install's wait (wizard_install.py)."""
        raise NotImplementedError

    def _follow_install(self) -> None:
        """A scan that finds the agent ends the install's wait (wizard_install.py)."""
        raise NotImplementedError

    def _show_pick(self) -> None:
        """The install's methods and command (wizard_install.py)."""
        raise NotImplementedError

    def _follow_form(self) -> None:
        """A scan that brings the machine or the sign-in moves the form on (wizard_form.py)."""
        raise NotImplementedError

    def _form_busy_text(self) -> str:
        """The subscription's wait (wizard_form.py)."""
        raise NotImplementedError
