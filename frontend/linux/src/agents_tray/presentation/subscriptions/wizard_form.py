"""The subscription on the chosen machine (the Windows client's AddSubscriptionViewModel.Form.cs).

Claude's in a folder of its own (then `claude auth login` there); for Codex or Antigravity signed in there, another
subscription with a folder of its own
(then its sign-in); not signed in, the main subscription's sign-in in a terminal (with the name it gets in the tray,
when one is typed: it is "Main" otherwise), then a wait until the scan sees it. A server that is still connecting (right
after its setup) is waited for first. A subscription added on this computer goes on to its browser profile
(wizard_browser.py); a server's closes the window, and the card shows its tile.
"""

from __future__ import annotations

import logging

from agents_tray.domain import accounts, agents
from agents_tray.presentation.settings.editors import SeedChoice
from agents_tray.presentation.settings.vm_support import start
from agents_tray.presentation.subscriptions import wizard_machines
from agents_tray.presentation.subscriptions.models import AddSubscriptionStep, SubscriptionForm
from agents_tray.presentation.subscriptions.wizard_browser import BrowserPart
from agents_tray.protocol.models import Account, AgentKind, TransferKind

_log = logging.getLogger(__name__)

_NEW_FOLDER_KINDS: tuple[TransferKind, ...] = (TransferKind.SKILLS, TransferKind.RULES, TransferKind.SERVERS)


class FormPart(BrowserPart):
    @property
    def form(self) -> SubscriptionForm:
        return self._form

    @property
    def show_folder_form(self) -> bool:
        return self._form == SubscriptionForm.FOLDER

    @property
    def show_sign_in(self) -> bool:
        return self._form == SubscriptionForm.SIGN_IN

    @property
    def show_add_button(self) -> bool:
        """The step's Add: the folder's form; Done after it, on the browser profile's."""
        return self._form in (SubscriptionForm.FOLDER, SubscriptionForm.BROWSER)

    @property
    def sign_in_intro(self) -> str:
        """ "Codex is not signed in on build box yet: …\""""
        return self._texts.format_with(self._texts.sign_in_intro, self.agent_name, self._place(self._target))

    @property
    def signed_in(self) -> bool:
        """The sign-in was seen."""
        return self._signed_in

    @property
    def done_text(self) -> str:
        if not self._signed_in:
            return ""
        return self._texts.format_with(self._texts.signed_in_done, self.agent_name, self._place(self._target))

    @property
    def add_text(self) -> str:
        """The step's action: Add and sign in; Done on the browser profile's form."""
        return self._texts.browser_step_done if self._form == SubscriptionForm.BROWSER else self._texts.codex_add_button

    @property
    def can_add(self) -> bool:
        match self._form:
            case SubscriptionForm.FOLDER:
                return not self.folder.busy and self._seeds_read
            case SubscriptionForm.BROWSER:
                return not self._creating_browser_profile
            case _:
                return False

    @property
    def can_sign_in(self) -> bool:
        return self.show_sign_in and not self._signed_in

    def add(self) -> None:
        if not self.can_add:
            return
        if self._form == SubscriptionForm.BROWSER:
            self._finish_browser_form()
        else:
            self.folder.confirm()

    @property
    def sign_in_name(self) -> str:
        """The name the main subscription gets in the tray before its sign-in starts; empty keeps the one it has."""
        return self._sign_in_name

    @sign_in_name.setter
    def sign_in_name(self, value: str) -> None:
        if self._set("sign_in_name", value or ""):
            self._set_sign_in_error(None)

    @property
    def sign_in_name_hint(self) -> str:
        """What the name field shows while it is empty: the name a main subscription starts with."""
        return accounts.DEFAULT_MAIN_NAME

    @property
    def sign_in_error(self) -> str | None:
        """Why the name was refused (taken, too long); None otherwise."""
        return self._sign_in_error

    @property
    def has_sign_in_error(self) -> bool:
        return self._sign_in_error is not None

    def sign_in(self) -> None:
        """The name first, when one is typed (a refusal stops here, shown under the field), then the terminal."""
        if not self.can_sign_in:
            return
        name = self._sign_in_name.strip()
        if not name:
            self._start_sign_in()
            return
        start(self._name_then_sign_in(name, self._target), _log, "add subscription: the main subscription's name")

    async def _name_then_sign_in(self, name: str, machine: str | None) -> None:
        self._set_sign_in_error(await self._actions.rename_main(machine, self.agent, name))
        # Refused, or the step was left while the backend saved it.
        if self._sign_in_error is not None or machine != self._target or not self.can_sign_in:
            return
        self._start_sign_in()

    def _start_sign_in(self) -> None:
        self._actions.sign_in(self._target, self.agent)
        self._sign_in_started = True
        self._refresh()

    def _set_sign_in_error(self, value: str | None) -> None:
        if self._set("sign_in_error", value):
            self.changed("has_sign_in_error")

    def _enter_subscription(self) -> None:
        self._seeds_read = False
        self._sign_in_started = False
        self._set_signed_in(False)
        self.sign_in_name = ""
        self._set_sign_in_error(None)
        self._set_form(SubscriptionForm.WAITING)
        self._go_to(AddSubscriptionStep.SUBSCRIPTION)
        self.changed("sign_in_intro")
        self._follow_form()
        self._refresh()

    def _follow_form(self) -> None:
        """The form once the machine can be asked; a sign-in seen; a login made meanwhile elsewhere."""
        if not wizard_machines.is_ready(self._facts, self._target):
            return
        signed_in = wizard_machines.is_signed_in(self._facts, self._target, self.agent)
        match self._form:
            case SubscriptionForm.WAITING if self.agent == AgentKind.CLAUDE:
                self._start_folder_form()
            case SubscriptionForm.WAITING if signed_in:
                self._start_folder_form()
            case SubscriptionForm.SIGN_IN if signed_in and not self._sign_in_started:
                self._start_folder_form()
            case SubscriptionForm.WAITING:
                self._set_form(SubscriptionForm.SIGN_IN)
            case SubscriptionForm.SIGN_IN if signed_in:
                self._set_signed_in(True)
            case _:
                pass

    def _form_busy_text(self) -> str:
        t = self._texts
        if self._form == SubscriptionForm.WAITING:
            return t.format_with(t.waiting_for_machine, self._server_name(self._target or ""))
        return t.waiting_for_sign_in if self._sign_in_started and not self._signed_in else ""

    def _set_signed_in(self, value: bool) -> None:
        if self._set("signed_in", value):
            self.changed("done_text", "close_text", "can_sign_in")

    def _start_folder_form(self) -> None:
        """Another subscription's form, offering what the agent's master there has to copy."""
        self._seeds_read = False
        self.folder.reset(self.agent, self._texts, (), self._actions.master_name(self._target, self.agent))
        self._set_form(SubscriptionForm.FOLDER)
        start(self._load_seeds(self._target), _log, "add subscription: what the master has")

    async def _load_seeds(self, machine: str | None) -> None:
        seeds = await self._actions.seed_choices(machine, self.agent)
        if not self.is_subscription_step or machine != self._target or self._form != SubscriptionForm.FOLDER:
            return
        t = self._texts
        self.folder.reset(
            self.agent,
            t,
            tuple(SeedChoice(item, t.seed_name(item)) for item in seeds),
            self._actions.master_name(machine, self.agent),
            tuple((account.id, self._source_text(account)) for account in self._actions.subscriptions_on(machine)),
            machine is None,
        )
        self._seeds_read = True
        self._raise_buttons()

    def _source_text(self, account: Account) -> str:
        """A source of the new subscription's skills, rules and MCP servers: "Work (Codex)"."""
        t = self._texts
        return t.format_with(t.add_source_name, t.account_name(account), agents.display_name(account.agent))

    async def _preview_sources(self, agent: AgentKind, sources: tuple[str, ...]) -> tuple[str, ...] | None:
        """What the ticked sources would copy into the new folder on the chosen machine, in lines; None when the
        backend refused."""
        machine = self._target
        answer = await self._actions.transfer_preview(machine, None, agent, sources, _NEW_FOLDER_KINDS)
        if answer.report is None:
            return None
        t = self._texts
        names = {account.id: self._source_text(account) for account in self._actions.subscriptions_on(machine)}
        several = len(sources) > 1
        return tuple(
            line
            for change in answer.report.changes
            for line in t.transfer_lines(change, agent, lambda id: names.get(id, id), several)
        )

    async def _confirm_folder(self) -> None:
        folder = self.folder
        folder.busy = True
        try:
            folder.error = await self._actions.add_folder_account(
                self._target, self.agent, folder.name, folder.chosen, folder.chosen_sources, folder.connect_memory
            )
        finally:
            folder.busy = False
        if folder.error is None:
            # This computer's subscription goes on to its browser profile; a server's is done.
            if self._target is None:
                self._start_browser_form(folder.name.strip())
            else:
                self.close()
