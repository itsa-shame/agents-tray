"""The Add machine window (docs/remote-agents/PLAN.md, Setting a machine up; docs/remote-agents/ui.md; the Windows
client's Components/Machines/ViewModels/AddMachineViewModel.cs): a flow of steps — the server and its login, the host
key confirmed, the name, the key and the agents with decision 22's note, the probe's findings (a refusal worded with
what to do; a server part there already offers decision 20's choice), then the setup's steps with their output, Cancel,
and Retry after a failure. The password never enters this view model: the view's password box is read at the probe's
call only and cleared when it returns and when the window closes (attach_password).

The C# class is split: add_machine_base.py (the step, busy, errors, Back), add_machine_server.py, add_machine_access.py,
add_machine_check.py, add_machine_install.py, and this module (construction, closing, the texts).

What a view watches (each raised through `changed(name)`):

    window: t, step, steps (AddStepItem: number, name, is_current, is_done, is_ahead), is_server_step,
        is_host_key_step, is_access_step, is_check_step, is_install_step, is_busy, busy_text, error, has_error,
        error_detail, has_error_detail, can_go_back
    server: address, port_text, login (each two-way), auth, is_password_auth, is_key_file_auth, is_ssh_config_auth,
        password_label, key_file (two-way), password_again
    host key: host_key_type, fingerprint, host_key_trusted, host_key_untrusted, host_key_moved
    access: name (two-way), key_options (SelectOption[str]: the .pub path), has_no_keys, selected_key, agent_choices
        (AgentChoice: id, name, is_checked), can_check
    check: findings (ProbeFinding: label, value), refusal_text, refusal_detail, has_refusal, existing_text,
        has_existing, set_up_text, can_set_up, can_clean_first, clean (a CleanMachineViewModel once Clean first was
        chosen, else None), is_cleaning_first
    install: run (a RunViewModel), succeeded, done_text, can_retry

Its controls: go_back(), choose_auth(auth), browse_key(), next(), trust(), choose_key(path), new_key(),
toggle_agent(agent), check(), set_up(), clean_first(), cancel_run(), retry(), close(). Events: `close_requested`
(Signal: Close or Cancel), `machine_added` (Event[Machine]: a server was set up, as stored). The view calls
attach_password(read, clear) once with its password box; the shell calls closed() when the window closes and
show_texts(texts) when the language changes.
"""

from __future__ import annotations

from collections.abc import Callable, Sequence

from agents_toolkit.events import Event, Signal
from agents_toolkit.presentation.machines.actions import MachinesActions
from agents_toolkit.presentation.machines.add_machine_access import AccessPart
from agents_toolkit.presentation.machines.add_machine_check import CheckPart
from agents_toolkit.presentation.machines.add_machine_install import InstallPart
from agents_toolkit.presentation.machines.add_machine_server import ServerPart
from agents_toolkit.presentation.machines.models import AddMachineEmbedding, AddMachineStep
from agents_toolkit.presentation.machines.run_view_model import RunViewModel
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import AgentKind, Machine


class AddMachineViewModel(InstallPart, CheckPart, AccessPart, ServerPart):
    def __init__(
        self,
        actions: MachinesActions,
        texts: Texts,
        agents_here: Sequence[AgentKind],
        embedding: AddMachineEmbedding | None = None,
    ) -> None:
        """agents_here: the agents installed on this computer: the ones the form offers to install, ticked (Claude
        when none is). embedding: the flow the steps run inside; None for the Add machine window of its own."""
        super().__init__()
        self._actions = actions
        self._texts = texts
        self._embedding = embedding
        chosen = frozenset(agents_here) if agents_here else frozenset({AgentKind.CLAUDE})
        self._chosen = chosen | {embedding.required_agent} if embedding is not None else chosen
        self._read_password = lambda: ""
        self._clear_password = lambda: None
        self.run = RunViewModel(texts)
        self.close_requested = Signal()
        self.machine_added = Event[Machine]()
        self._unsubscribe = actions.progress.connect(self.run.apply)
        self.run.watch_all(lambda _: self.changed("can_retry"))
        self._show_agents()
        self._raise_steps()

    def attach_password(self, read: Callable[[], str], clear: Callable[[], None]) -> None:
        """The view's password box: read only when the probe's login is made, cleared when the probe returns and when
        the window closes. Not a property of this view model, so the password is never kept here."""
        self._read_password = read
        self._clear_password = clear

    def closed(self) -> None:
        """The window closed: the setup session ends (its password forgotten), the box is cleared, reports go."""
        self._end_session()
        self._clear_password()
        self._unsubscribe()
        if self._clean is not None:
            self._clean.detach()

    def show_texts(self, texts: Texts) -> None:
        self._texts = texts
        self.run.show_texts(texts)
        if self._clean is not None:
            self._clean.show_texts(texts)
        self._show_agents()
        self._raise_steps()
        self.changed("t", "password_label")

    def go_back(self) -> None:
        if not self.can_go_back:
            return
        if self._step == AddMachineStep.SERVER:
            if self._embedding is not None:
                self._embedding.leave()
            return
        match self._step:
            case AddMachineStep.CHECK:
                self._set_step(AddMachineStep.ACCESS)
            case AddMachineStep.ACCESS:
                self._set_step(AddMachineStep.HOST_KEY)
            case _:
                self._set_step(AddMachineStep.SERVER)
