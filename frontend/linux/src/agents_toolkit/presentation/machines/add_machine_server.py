"""The Add machine window's first two steps (the Windows client's AddMachineViewModel.Server.cs): the server (address,
port, login, how it signs in, a key file or "as in my SSH configuration", the password box's label) checked as ssh
would read it, then its host key read and shown, and trusted once the user confirms it (a key that changed meanwhile is
shown again, untrusted)."""

from __future__ import annotations

import logging

from agents_toolkit.presentation.machines.add_machine_base import AddMachineBase
from agents_toolkit.presentation.machines.models import AddMachineStep
from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.protocol.models import HostKeyOffer, SetupAuth
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)


class ServerPart(AddMachineBase):
    @property
    def address(self) -> str:
        return self._address

    @address.setter
    def address(self, value: str) -> None:
        self._set("address", value)

    @property
    def port_text(self) -> str:
        return self._port_text

    @port_text.setter
    def port_text(self, value: str) -> None:
        self._set("port_text", value)

    @property
    def login(self) -> str:
        return self._login

    @login.setter
    def login(self, value: str) -> None:
        self._set("login", value)

    @property
    def auth(self) -> SetupAuth:
        return self._auth

    @property
    def is_ssh_config_auth(self) -> bool:
        return self._auth == SetupAuth.SSH_CONFIG

    @property
    def password_label(self) -> str:
        """The login's password, or a key login's sudo password (optional)."""
        return self._texts.password_field if self.is_password_auth else self._texts.sudo_password_field

    @property
    def key_file(self) -> str:
        return self._key_file

    @key_file.setter
    def key_file(self, value: str) -> None:
        self._set("key_file", value)

    @property
    def password_again(self) -> bool:
        """ "Enter the password again" after a probe used it (a retry, a step back)."""
        return self._password_again

    @property
    def host_key_type(self) -> str:
        return self._host_key_type

    @property
    def fingerprint(self) -> str:
        return self._fingerprint

    @property
    def host_key_trusted(self) -> bool:
        """The tray's or the user's known hosts trust this key already: nothing to confirm."""
        return self._host_key_trusted

    @property
    def host_key_untrusted(self) -> bool:
        return not self._host_key_trusted

    @property
    def host_key_moved(self) -> bool:
        """The server presented another key at the confirmation: compare again."""
        return self._host_key_moved

    def choose_auth(self, auth: SetupAuth) -> None:
        if self._set("auth", auth):
            self.changed("is_password_auth", "is_key_file_auth", "is_ssh_config_auth", "password_label")

    def browse_key(self) -> None:
        start(self._browse_key(), _log, "add machine: pick a key file")

    def next(self) -> None:
        """The server step's Next: the values checked, then the host key read."""
        start(self._read_host_key(), _log, "add machine: read the host key")

    def trust(self) -> None:
        """ "Trust and continue" (Next when the key is trusted already)."""
        start(self._trust(), _log, "add machine: trust the host key")

    def _set_password_again(self, value: bool) -> None:
        self._set("password_again", value)

    async def _browse_key(self) -> None:
        picked = await self._actions.pick_key_file()
        if picked is not None:
            self.key_file = picked

    async def _read_host_key(self) -> None:
        """Next on the server step: the host key as the server presents it now."""
        if self._is_busy:
            return
        server = self._checked_server()
        if server is None:
            return
        # Another server, or another login: the session of an earlier probe is of no use any more.
        self._end_session()
        self._busy(self._texts.reading_host_key)
        try:
            self._show_offer(await self._actions.host_key(server[0], server[1]))
        except BackendError as error:
            self._set_error(self._texts.fail_failed, error.message)
        finally:
            self._set_busy(False)

    def _show_offer(self, offer: HostKeyOffer) -> None:
        if offer.failure is not None:
            self._show_failure(offer.failure)
            return
        self._show_key(offer)
        self._set_moved(False)
        self._set_step(AddMachineStep.HOST_KEY)

    def _show_key(self, offer: HostKeyOffer) -> None:
        self._set("host_key_type", offer.key_type or "")
        self._set("fingerprint", offer.fingerprint or "")
        if self._set("host_key_trusted", offer.trusted):
            self.changed("host_key_untrusted")

    def _set_moved(self, value: bool) -> None:
        self._set("host_key_moved", value)

    async def _trust(self) -> None:
        """Trusted while the server still presents that key; else the new one is shown."""
        if self._is_busy:
            return
        server = self._checked_server()
        if server is None:
            return
        if self._host_key_trusted:
            self._enter_access()
            return
        self._busy(self._texts.reading_host_key)
        try:
            offer = await self._actions.trust_host_key(server[0], server[1], self._fingerprint)
            if offer.failure is not None:
                self._show_failure(offer.failure)
            elif offer.trusted:
                # Recorded before Access opens: Back from there shows the key as trusted and goes on without asking.
                self._show_key(offer)
                self._enter_access()
            else:
                self._set("host_key_type", offer.key_type or "")
                self._set("fingerprint", offer.fingerprint or "")
                self._set_moved(True)
        except BackendError as error:
            self._set_error(self._texts.fail_failed, error.message)
        finally:
            self._set_busy(False)
