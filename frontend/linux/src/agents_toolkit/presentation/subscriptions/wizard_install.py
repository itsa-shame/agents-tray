"""The agent's install, where the chosen machine lacks it (the Windows client's AddSubscriptionViewModel.Install.cs):
the methods (its own installer first, as Settings › Installations offers them), the command the picked one runs,
Install (a terminal there), then a wait until the scan finds the agent, which goes on to the subscription. Install can
be pressed again (a closed terminal, another method)."""

from __future__ import annotations

import logging
from types import MappingProxyType

from agents_toolkit.presentation.settings import install_picks
from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.presentation.subscriptions import wizard_machines
from agents_toolkit.presentation.subscriptions.models import AddSubscriptionStep, MethodOption
from agents_toolkit.presentation.subscriptions.wizard_base import WizardBase
from agents_toolkit.protocol.models import InstallMethod, SwitchBlock, SwitchPlan, SwitchPlanUnsupported
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)


class InstallPart(WizardBase):
    @property
    def install_intro(self) -> str:
        """ "Codex is not installed on build box. …\""""
        return self._texts.format_with(self._texts.install_agent_intro, self.agent_name, self._place(self._target))

    @property
    def method_options(self) -> tuple[MethodOption, ...]:
        return self._method_options

    @property
    def install_help(self) -> str:
        """The command the picked method runs in the terminal, or why it cannot."""
        return self._install_help

    @property
    def can_install(self) -> bool:
        return self.is_agent_step and self._pick.can_install

    def choose_method(self, method: InstallMethod) -> None:
        self._method = method
        self._show_pick()

    def install(self) -> None:
        method = self._pick.method
        if not self.can_install or method is None:
            return
        self._actions.install_agent(self._target, self.agent, method)
        self._install_started = True
        self._refresh()

    def _enter_install(self) -> None:
        self._methods = None
        self._method = None
        self._plans = MappingProxyType({})
        self._planning = frozenset()
        self._install_started = False
        self._go_to(AddSubscriptionStep.AGENT)
        self._show_pick()
        self.changed("install_intro")
        start(self._load_methods(self._target), _log, "add subscription: the install methods")

    def _follow_install(self) -> None:
        """The scan finds the agent there (installed by the terminal, or by anyone): on to the subscription."""
        if wizard_machines.is_installed(self._facts, self._target, self.agent) is True:
            self._enter_subscription()

    def _install_busy_text(self) -> str:
        t = self._texts
        if self._install_started:
            return t.format_with(t.waiting_for_install, self.agent_name, self._place(self._target))
        if self._methods is None and self._error is None:
            return t.format_with(t.reading_install_methods, self.agent_name)
        return ""

    async def _load_methods(self, machine: str | None) -> None:
        t = self._texts
        try:
            methods = await self._actions.install_methods(machine, self.agent)
        except BackendError as error:
            methods = ()
            self._set_error(t.format_with(t.install_methods_failed, self.agent_name), error.message)
        # The person went back meanwhile, or to another machine.
        if not self.is_agent_step or machine != self._target:
            return
        self._methods = tuple(methods)
        if not methods and self._error is None:
            self._set_error(t.format_with(t.install_no_method, self.agent_name, self._place(machine)), "")
        self._show_pick()
        self._refresh()

    def _show_pick(self) -> None:
        """The methods with the picked one and the line under them; a plan not made yet is asked for."""
        pick = install_picks.pick(self._methods, self._method, self._plan_of, self._texts)
        self._pick = pick
        self._set(
            "method_options",
            tuple(MethodOption(option.method, option.text, option.method == pick.method) for option in pick.options),
        )
        self._set("install_help", pick.help)
        self._raise_buttons()

    def _plan_of(self, method: InstallMethod) -> SwitchPlan | None:
        known = self._plans.get(method)
        if known is not None:
            return known
        if method not in self._planning:
            self._planning = self._planning | {method}
            start(self._load_plan(self._target, method), _log, "add subscription: an install's plan")
        # A plan that came at once (no wait for the backend) is used now.
        return self._plans.get(method)

    async def _load_plan(self, machine: str | None, method: InstallMethod) -> None:
        try:
            plan: SwitchPlan = await self._actions.plan_install(machine, self.agent, method)
        except BackendError:
            # A plan the backend cannot make shows as one that cannot run (as on the Installations page).
            plan = SwitchPlanUnsupported(reason=SwitchBlock.UNKNOWN_INSTALL)
        if not self.is_agent_step or machine != self._target:
            return
        self._plans = MappingProxyType({**self._plans, method: plan})
        self._show_pick()
