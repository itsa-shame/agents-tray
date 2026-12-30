"""The Add machine window's access step (the Windows client's AddMachineViewModel.Access.cs): the server's name in the
tray, the public key the agents' account gets (one of the user's `~/.ssh/*.pub`, or a new pair made there), the agents
to install, and decision 22's note."""

from __future__ import annotations

import logging
import posixpath
from collections.abc import Sequence

from agents_toolkit.domain import agents
from agents_toolkit.presentation.machines.add_machine_base import AddMachineBase
from agents_toolkit.presentation.machines.models import AddMachineStep, AgentChoice
from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.protocol.models import AgentKind, PublicKeyFile
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)

_ED25519 = "ssh-ed25519"


class AccessPart(AddMachineBase):
    @property
    def name(self) -> str:
        return self._name

    @name.setter
    def name(self, value: str) -> None:
        self._set("name", value)

    @property
    def key_options(self) -> tuple[SelectOption[str], ...]:
        """The user's public keys: "id_ed25519.pub · ssh-ed25519 · SHA256:…", the path as the value."""
        return self._key_options

    @property
    def has_no_keys(self) -> bool:
        return not self._key_options and self._keys_read

    @property
    def selected_key(self) -> str | None:
        """The chosen `.pub` file's path; None before one is chosen."""
        return self._selected_key

    @property
    def agent_choices(self) -> tuple[AgentChoice, ...]:
        return self._agent_choices

    def choose_key(self, path: str) -> None:
        self._select_key(path)

    def new_key(self) -> None:
        start(self._create_key(), _log, "add machine: make a key pair")

    @property
    def required_agent_note(self) -> str:
        """Inside another flow: why its agent stays ticked ("Codex is installed for the new subscription"); else ""."""
        if self._embedding is None:
            return ""
        agent = agents.display_name(self._embedding.required_agent)
        return self._texts.format_with(self._texts.agent_required_note, agent)

    @property
    def agents_sudo(self) -> bool:
        """The agents may run anything as root without a password (the setup's sudoers rule): off unless ticked.
        Packages from the server's repositories they install either way, through the helper."""
        return self._agents_sudo

    def toggle_agents_sudo(self) -> None:
        self._agents_sudo = not self._agents_sudo
        self.changed("agents_sudo")

    def toggle_agent(self, agent: AgentKind) -> None:
        if self._embedding is not None and agent == self._embedding.required_agent:
            return
        self._chosen = self._chosen - {agent} if agent in self._chosen else self._chosen | {agent}
        self._show_agents()

    def _enter_access(self) -> None:
        """The access step opens: the name starts as the address; the keys are read once."""
        if not self._name.strip():
            self.name = self._address.strip()
        self._set_step(AddMachineStep.ACCESS)
        if not self._keys_read:
            start(self._read_keys(), _log, "add machine: read the keys")

    def _select_key(self, path: str | None) -> None:
        if self._set("selected_key", path):
            self.changed("can_check")

    async def _read_keys(self) -> None:
        self._busy(self._texts.checking)
        try:
            self._show_keys(await self._actions.public_keys(), None)
        except BackendError as error:
            self._set_error(self._texts.fail_failed, error.message)
        finally:
            self._set_busy(False)

    async def _create_key(self) -> None:
        if self._is_busy:
            return
        self._busy(self._texts.checking)
        try:
            created = await self._actions.create_key()
            kept = tuple(key for key in self._keys if key.path != created.path)
            self._show_keys((*kept, created), created.path)
        except BackendError as error:
            self._set_error(self._texts.fail_failed, error.message)
        finally:
            self._set_busy(False)

    def _show_keys(self, keys: Sequence[PublicKeyFile], select: str | None) -> None:
        """The keys listed; the chosen one kept, else `select`, else an ed25519 one, else the first."""
        self._keys = tuple(keys)
        self._keys_read = True
        self._set("key_options", tuple(SelectOption(key.path, self._key_text(key)) for key in keys))
        if select is None:
            if any(key.path == self._selected_key for key in keys):
                select = self._selected_key
            else:
                ed25519 = next((key.path for key in keys if key.type == _ED25519), None)
                select = ed25519 if ed25519 is not None else (keys[0].path if keys else None)
        self._select_key(select)
        self.changed("has_no_keys")

    def _key_text(self, key: PublicKeyFile) -> str:
        text = f"{posixpath.basename(key.path)} · {key.type} · {key.fingerprint}"
        return self._texts.format_with(self._texts.key_in_agent, text) if key.identity_file is None else text

    def _show_agents(self) -> None:
        required = self._embedding.required_agent if self._embedding is not None else None
        self._set(
            "agent_choices",
            tuple(
                AgentChoice(agent, agents.display_name(agent), agent in self._chosen, agent == required)
                for agent in agents.ALL
            ),
        )
        self.changed("required_agent_note")
