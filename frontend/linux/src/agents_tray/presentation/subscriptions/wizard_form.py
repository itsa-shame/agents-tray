"""The subscription on the chosen machine (the Windows client's AddSubscriptionViewModel.Form.cs).

Claude's in a folder of its own (then `claude auth login` there), or from a setup token instead (Get a token… runs
`claude setup-token` there); for Codex or Antigravity signed in there, another subscription with a folder of its own
(then its sign-in); not signed in, the main subscription's sign-in in a terminal (with the name it gets in the tray,
when one is typed: it is "Main" otherwise), then a wait until the scan sees it. A server that is still connecting (right
after its setup) is waited for first. A subscription added closes the window; the card shows its tile.
"""

from __future__ import annotations

import logging

from agents_tray.domain import accounts
from agents_tray.presentation.settings.editors import SeedChoice
from agents_tray.presentation.settings.vm_support import start
from agents_tray.presentation.subscriptions import wizard_machines
from agents_tray.presentation.subscriptions.models import AddSubscriptionStep, SubscriptionForm
from agents_tray.presentation.subscriptions.wizard_base import WizardBase
from agents_tray.protocol.models import AgentKind

_log = logging.getLogger(__name__)


class FormPart(WizardBase):
    @property
    def form(self) -> SubscriptionForm:
        return self._form

    @property
    def show_token_form(self) -> bool:
        return self._form == SubscriptionForm.TOKEN

    @property
    def show_folder_form(self) -> bool:
        return self._form == SubscriptionForm.FOLDER

    @property
    def show_sign_in(self) -> bool:
        return self._form == SubscriptionForm.SIGN_IN

    @property
    def can_use_folder(self) -> bool:
        """Claude's token form: the way back to a subscription with a folder of its own."""
        return self._form == SubscriptionForm.TOKEN and self.agent == AgentKind.CLAUDE

    def use_token(self) -> None:
        """Claude's folder form: a setup-token subscription instead."""
        if self._form == SubscriptionForm.FOLDER and self.agent == AgentKind.CLAUDE:
            self.token.reset()
            self._set_form(SubscriptionForm.TOKEN)
            self._raise_buttons()

    def use_folder(self) -> None:
        """Claude's token form: a subscription with a folder of its own instead."""
        if self.can_use_folder:
            self._start_folder_form()
            self._raise_buttons()

    @property
    def show_add_button(self) -> bool:
        """The step's Add: Claude's form, or another folder's."""
        return self._form in (SubscriptionForm.TOKEN, SubscriptionForm.FOLDER)

    @property
    def token_note(self) -> str:
        """Under Claude's form on a server: the token's terminal runs there, the subscription is the server's."""
        if self._target is None:
            return ""
        return self._texts.format_with(self._texts.token_on_server_note, self._place(self._target))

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
        """The step's action: Add (Claude), Add and sign in (another folder)."""
        return self._texts.codex_add_button if self._form == SubscriptionForm.FOLDER else self._texts.add_button

    @property
    def can_add(self) -> bool:
        match self._form:
            case SubscriptionForm.TOKEN:
                return not self.token.busy
            case SubscriptionForm.FOLDER:
                return not self.folder.busy and self._seeds_read
            case _:
                return False

    @property
    def can_sign_in(self) -> bool:
        return self.show_sign_in and not self._signed_in

    def add(self) -> None:
        if not self.can_add:
            return
        if self._form == SubscriptionForm.TOKEN:
            self.token.confirm()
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
        self.token.reset()
        self._seeds_read = False
        self._sign_in_started = False
        self._set_signed_in(False)
        self.sign_in_name = ""
        self._set_sign_in_error(None)
        self._set_form(SubscriptionForm.WAITING)
        self._go_to(AddSubscriptionStep.SUBSCRIPTION)
        self.changed("token_note", "sign_in_intro")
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
        )
        self._seeds_read = True
        self._raise_buttons()

    async def _confirm_token(self) -> None:
        token = self.token
        token.busy = True
        try:
            token.error = await self._actions.add_account(self._target, token.name, token.token)
        finally:
            token.busy = False
        if token.error is not None:
            return
        token.reset()
        self.close()

    async def _confirm_folder(self) -> None:
        folder = self.folder
        folder.busy = True
        try:
            folder.error = await self._actions.add_folder_account(self._target, self.agent, folder.name, folder.chosen)
        finally:
            folder.busy = False
        if folder.error is None:
            self.close()
