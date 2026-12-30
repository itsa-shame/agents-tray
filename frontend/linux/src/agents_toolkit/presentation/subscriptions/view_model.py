"""The Add subscription window (docs/remote-agents/ui.md, Add subscription; the Windows client's
Components/Subscriptions/ViewModels/AddSubscriptionViewModel.cs), opened for one agent from the card's "+" or the tray
menu: the machine (this computer, a stored server, a new server), then the agent's install where it is missing, or Add
machine's steps for a new server (its own view model, embedded), then the subscription there —
another Codex or Antigravity folder, or the main subscription's sign-in. The shell gives it the machines and every scan
(`show`); the waits (an install, a sign-in, a server connecting) end when they show what was waited for.

The C# class is split: wizard_base.py (the page, the header, the wait, errors, Close), wizard_machine.py,
wizard_install.py, wizard_form.py, and this module (construction, Back, closing, the facts and the texts).

What a view watches (each raised through `changed(name)`):

    window: t, title, step, steps (WizardStepItem), is_machine_step, is_agent_step, is_server_steps,
        is_subscription_step, show_own_page, busy_text, is_busy, error, has_error, error_detail, has_error_detail,
        can_go_back, close_text
    machine: machine_step_help, machine_options (MachineOption), can_next, server (an AddMachineViewModel while a new
        server's steps run, else None)
    install: install_intro, method_options (MethodOption), install_help, can_install
    subscription: form, show_folder_form, show_sign_in, show_browser_form, show_add_button, folder (AddFolderEditor),
        sign_in_intro, signed_in, done_text, add_text, can_add, can_sign_in
    browser profile (after a subscription added on this computer): browser_intro, browser_help, browser_options
        (SelectOption[str]: `browser/folder`, "" for none), selected_browser_option, has_no_browsers,
        can_create_browser_profile

Its controls: choose_machine(value), next(), choose_method(method), install(), add(), sign_in(),
choose_browser_profile(key), new_browser_profile(), go_back(), close().
Event: `close_requested` (Signal). The shell calls show(facts) with every scan and machines' change, closed() when the
window closes and show_texts(texts) when the language changes.
"""

from __future__ import annotations

from collections.abc import Callable

from agents_toolkit.events import Signal
from agents_toolkit.presentation.machines.add_machine_view_model import AddMachineViewModel
from agents_toolkit.presentation.machines.models import AddMachineEmbedding
from agents_toolkit.presentation.settings.editors import AddFolderEditor
from agents_toolkit.presentation.subscriptions.actions import AddSubscriptionActions
from agents_toolkit.presentation.subscriptions.models import AddSubscriptionStep, MachineFacts
from agents_toolkit.presentation.subscriptions.wizard_base import Route
from agents_toolkit.presentation.subscriptions.wizard_form import FormPart
from agents_toolkit.presentation.subscriptions.wizard_install import InstallPart
from agents_toolkit.presentation.subscriptions.wizard_machine import MachinePart
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import AgentKind


class AddSubscriptionViewModel(FormPart, InstallPart, MachinePart):
    def __init__(
        self,
        agent: AgentKind,
        actions: AddSubscriptionActions,
        texts: Texts,
        new_server: Callable[[AddMachineEmbedding], AddMachineViewModel],
    ) -> None:
        """new_server: makes Add machine's view model for a new server's steps inside this window."""
        super().__init__()
        self.agent = agent
        self._actions = actions
        self._texts = texts
        self._new_server = new_server
        self.close_requested = Signal()
        self.folder = AddFolderEditor(self._confirm_folder, self.close, self._reload_seeds)
        self.folder.watch_all(lambda _: self._raise_buttons())
        self._show_machines()
        self._refresh()

    def show(self, facts: MachineFacts) -> None:
        """The machines and the last scan, as the shell has them now; a wait ends when they show its end."""
        self._facts = facts
        self._show_machines()
        if self.is_agent_step:
            self._follow_install()
        if self.is_subscription_step:
            self._follow_form()
        self._refresh()

    def show_texts(self, texts: Texts) -> None:
        self._texts = texts
        if self._server is not None:
            self._server.show_texts(texts)
        self.folder.show_texts(texts)
        self._show_machines()
        if self.is_agent_step:
            self._show_pick()
        self.changed("t", "title", "machine_step_help", "install_intro", "sign_in_intro", "done_text", "add_text")
        if self.show_browser_form:
            self._raise_browser_form()
        self._refresh()

    def closed(self) -> None:
        """The window closed: a new server's session ends (its password forgotten)."""
        if self._server is not None:
            self._server.closed()

    def go_back(self) -> None:
        if not self.can_go_back:
            return
        if self.is_subscription_step and self._route == Route.NEW_SERVER and self._server is not None:
            # The server is stored now: the machine step offers it, and "A new server…" starts afresh.
            self._server.closed()
            self._set("server", None)
        self._go_to(AddSubscriptionStep.MACHINE)
