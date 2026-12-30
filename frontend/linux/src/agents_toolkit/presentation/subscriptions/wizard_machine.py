"""The Add subscription window's machine step (the Windows client's AddSubscriptionViewModel.Machine.cs): this computer,
each stored server (one that is not connected cannot be chosen and says why), "A new server…"; each says whether the
agent is there. Until the person picks one, the first machine that has the agent is chosen, else this computer. Next
goes to the agent's install where it is missing, to Add machine's steps for a new server (embedded, with the agent
ticked), else to the subscription."""

from __future__ import annotations

from dataclasses import dataclass

from agents_toolkit.presentation.machines import machine_states
from agents_toolkit.presentation.machines.add_machine_view_model import AddMachineViewModel
from agents_toolkit.presentation.machines.models import AddMachineEmbedding
from agents_toolkit.presentation.subscriptions import wizard_machines
from agents_toolkit.presentation.subscriptions.models import NEW_SERVER, AddSubscriptionStep, MachineOption
from agents_toolkit.presentation.subscriptions.wizard_base import Route, WizardBase
from agents_toolkit.protocol.models import LOCAL_MACHINE_ID, Machine, is_local_machine


@dataclass(frozen=True, slots=True)
class _Offer:
    """A machine the step offers, with what is known of the agent there (None: not known yet)."""

    value: str
    text: str
    detail: str
    is_enabled: bool
    installed: bool | None


class MachinePart(WizardBase):
    @property
    def machine_step_help(self) -> str:
        """ "Which machine the Codex subscription is for. …\""""
        return self._texts.format_with(self._texts.machine_step_help, self.agent_name)

    @property
    def machine_options(self) -> tuple[MachineOption, ...]:
        return self._machine_options

    @property
    def server(self) -> AddMachineViewModel | None:
        """A new server's steps while they run (Add machine's view model, embedded); None before and after."""
        return self._server

    @property
    def can_next(self) -> bool:
        """Next: a new server, or a machine that can be asked now and whose agents are known."""
        if not self.is_machine_step:
            return False
        if self._choice == NEW_SERVER:
            return True
        offer = self._offer(self._choice)
        return offer is not None and offer.is_enabled and offer.installed is not None

    def prefer(self, machine_id: str) -> None:
        """The machine the window was opened for (the Subscriptions page's): chosen as if picked, while it can be."""
        self.choose_machine(machine_id)

    def choose_machine(self, value: str) -> None:
        offer = self._offer(value)
        if not self.is_machine_step or offer is None or not offer.is_enabled:
            return
        self._choice = value
        self._chosen_by_person = True
        self._show_machines()
        self._refresh()

    def next(self) -> None:
        if not self.can_next:
            return
        if self._choice == NEW_SERVER:
            self._start_server()
            return
        self._target = None if is_local_machine(self._choice) else self._choice
        self._route = self._route_of(self._choice)
        if self._route == Route.INSTALL:
            self._enter_install()
        else:
            self._enter_subscription()

    def _show_machines(self) -> None:
        offers = self._offers()
        if not self._chosen_by_person or all(offer.value != self._choice for offer in offers):
            self._choice = next(
                (offer.value for offer in offers if offer.is_enabled and offer.installed is True), LOCAL_MACHINE_ID
            )
        options = tuple(
            MachineOption(offer.value, offer.text, offer.detail, offer.value == self._choice, offer.is_enabled)
            for offer in offers
        )
        self._set("machine_options", options)

    def _route_of(self, value: str) -> Route:
        if value == NEW_SERVER:
            return Route.NEW_SERVER
        offer = self._offer(value)
        return Route.INSTALL if offer is not None and offer.installed is False else Route.DIRECT

    def _offer(self, value: str) -> _Offer | None:
        return next((offer for offer in self._offers() if offer.value == value), None)

    def _offers(self) -> tuple[_Offer, ...]:
        """This computer, the stored servers in their order, a new server."""
        t = self._texts
        name = wizard_machines.local_name(self._facts)
        local = _Offer(
            LOCAL_MACHINE_ID,
            t.format_with(t.this_computer_option, name) if name else t.this_computer,
            self._agent_detail(LOCAL_MACHINE_ID),
            True,
            wizard_machines.is_installed(self._facts, LOCAL_MACHINE_ID, self.agent),
        )
        servers = tuple(self._server_offer(machine) for machine in self._facts.machines if not machine.is_local)
        created = _Offer(NEW_SERVER, t.new_server_option, t.format_with(t.new_server_note, self.agent_name), True, None)
        return (local, *servers, created)

    def _server_offer(self, server: Machine) -> _Offer:
        address = machine_states.address(server.endpoint)
        if not machine_states.is_available(server):
            reason = machine_states.unavailable_text(server, self._texts)
            return _Offer(server.id, server.name, f"{address} · {reason}", False, None)
        installed = wizard_machines.is_installed(self._facts, server.id, self.agent)
        return _Offer(server.id, server.name, f"{address} · {self._agent_detail(server.id)}", True, installed)

    def _agent_detail(self, machine_id: str) -> str:
        """ "Codex is installed", "Codex is not installed: the next step installs it", or "Reading…" while unknown."""
        t = self._texts
        match wizard_machines.is_installed(self._facts, machine_id, self.agent):
            case True:
                return t.format_with(t.agent_there, self.agent_name)
            case False:
                return t.format_with(t.agent_missing, self.agent_name)
            case None:
                return t.reading_machine

    def _start_server(self) -> None:
        """Add machine's steps, kept while the person goes back to the machine step and returns."""
        if self._server is None:
            server = self._new_server(
                AddMachineEmbedding(self.agent, lambda: self._go_to(AddSubscriptionStep.MACHINE), self._server_ready)
            )
            server.watch("step", self._refresh)
            server.close_requested.connect(self.close)
            self._set("server", server)
        self._route = Route.NEW_SERVER
        self._go_to(AddSubscriptionStep.SERVER)

    def _server_ready(self, machine: Machine) -> None:
        """The new server is set up (with the agent): the subscription goes there."""
        self._set_up_machine = machine
        self._target = machine.id
        self._choice = machine.id
        self._chosen_by_person = True
        self._route = Route.NEW_SERVER
        self._enter_subscription()
