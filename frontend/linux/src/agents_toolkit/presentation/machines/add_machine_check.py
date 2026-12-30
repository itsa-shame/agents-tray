"""The Add machine window's check step (the Windows client's AddMachineViewModel.Check.cs): the probe with the setup
login (the password read from the view's box for this one call), then what it found. A login the server or sudo refused
goes back to the server step with the reason; a server that cannot be set up as it is stays here with its refusal; a
server part there already offers decision 20's choice (update in place or set up again, else only Clean first, which
cleans through the setup session and goes on)."""

from __future__ import annotations

import logging

from agents_toolkit.domain import machines as machine_rules
from agents_toolkit.presentation.machines import existing_choices, probe_findings
from agents_toolkit.presentation.machines.add_machine_base import AddMachineBase, Server
from agents_toolkit.presentation.machines.clean_view_model import CleanMachineViewModel
from agents_toolkit.presentation.machines.models import AddMachineStep, ExistingAction, ProbeFinding
from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.protocol.models import MachineProbe, SetupAuth, SetupFailure, SetupFailureReason, SetupLogin
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)

_LOGIN_REASONS = frozenset(
    {
        SetupFailureReason.SSH_MISSING,
        SetupFailureReason.HOST_KEY_UNKNOWN,
        SetupFailureReason.HOST_KEY_CHANGED,
        SetupFailureReason.AUTHENTICATION_FAILED,
        SetupFailureReason.PASSWORD_EXPIRED,
        SetupFailureReason.UNREACHABLE,
        SetupFailureReason.SUDO_MISSING,
        SetupFailureReason.SUDO_PASSWORD_NEEDED,
        SetupFailureReason.WRONG_PASSWORD,
        SetupFailureReason.NOT_ALLOWED,
        SetupFailureReason.REQUIRE_TTY,
    }
)
"""The reasons that are the login's or the way to the server: fixed on the server step."""


class CheckPart(AddMachineBase):
    @property
    def findings(self) -> tuple[ProbeFinding, ...]:
        return self._findings

    @property
    def refusal_text(self) -> str:
        """Why the server cannot be set up as it is (the probe's failure), worded; empty for none."""
        return self._refusal_text

    @property
    def refusal_detail(self) -> str:
        return self._refusal_detail

    @property
    def has_refusal(self) -> bool:
        return len(self._refusal_text) > 0

    @property
    def existing_text(self) -> str:
        """Decision 20's text about the server part there; empty for none."""
        return self._existing_text

    @property
    def has_existing(self) -> bool:
        return len(self._existing_text) > 0

    @property
    def set_up_text(self) -> str:
        """What the set-up button says: Set up, Update in place, Set up again."""
        return self._set_up_text

    @property
    def can_clean_first(self) -> bool:
        """Clean first is offered: a server part is there and the session can clean it."""
        return self._session is not None and self.has_existing and self._clean is None

    @property
    def clean(self) -> CleanMachineViewModel | None:
        """The clean of the server part there, through the setup session (Clean first); None until chosen."""
        return self._clean

    @property
    def is_cleaning_first(self) -> bool:
        return self._clean is not None

    def check(self) -> None:
        """ "Check the server": the name and key checked, then the probe with the setup login."""
        start(self._check(), _log, "add machine: check the server")

    def clean_first(self) -> None:
        """Clean first: the clean's choices and run in place of the existing-install choice."""
        session = self._session
        if not self.can_clean_first or session is None:
            return
        clean = CleanMachineViewModel(self._actions, self._texts, self._name.strip(), None, session)

        def cleaned() -> None:
            # The session stays open after a clean that ended well: the setup follows through it.
            self._show_check_texts("", "", "")
            self._set_up_allowed = True
            self._set("set_up_text", self._texts.set_up)
            self._raise_check()

        def run_changed(_name: str) -> None:
            # A clean through the session that failed ends the session: a new probe opens another.
            if not clean.run.is_running and clean.run.has_failure:
                self._session = None
            self._raise_check()

        clean.cleaned.connect(cleaned)
        clean.run.watch_all(run_changed)
        self._set_clean(clean)
        self._raise_check()

    async def _check(self) -> None:
        if not self.can_check:
            return
        server = self._checked_server()
        if server is None:
            return
        if machine_rules.checked_name(self._name) is None:
            self._set_error(self._texts.machine_name_invalid, "")
            return
        password = self._read_password()
        if not password and self.is_password_auth and self._password_used:
            # The box was cleared after the last probe: it needs the password again.
            self._set("password_again", True)
            self._set_step(AddMachineStep.SERVER)
            self._set_error(self._texts.retry_needs_password, "")
            return
        await self._probe(server, password)

    async def _probe(self, server: Server, password: str) -> None:
        self._end_session()
        self._forget_check()
        self._set_step(AddMachineStep.CHECK)
        self._busy(self._texts.checking)
        address, port, user = server
        login = SetupLogin(
            address=address,
            port=port,
            user=user,
            auth=self._auth,
            identity_file=self._key_file.strip() if self._auth == SetupAuth.KEY_FILE else None,
            password=password or None,
        )
        try:
            probe = await self._actions.probe(login)
        except BackendError as error:
            failure = SetupFailure(reason=SetupFailureReason.FAILED, detail=error.message)
            probe = MachineProbe(failure=failure, free_megabytes=0, systemd=False, missing_packages=())
        finally:
            # The password lived for this call only.
            self._clear_password()
            self._password_used = bool(password) or self._password_used
            self._set_busy(False)
        self._show_probe(probe)

    def _show_probe(self, probe: MachineProbe) -> None:
        self._session = probe.session
        self._set("password_again", False)
        failure = probe.failure
        if probe.session is None and failure is not None and failure.reason in _LOGIN_REASONS:
            self._set_step(AddMachineStep.SERVER)
            self._set("password_again", self._password_used and self.is_password_auth)
            self._show_failure(failure)
            return
        texts = self._texts
        self._set("findings", probe_findings.of(probe, self._chosen_agents, texts) if probe.session else ())
        self._show_check_texts(
            texts.failure_text(failure.reason) if failure is not None else "",
            failure.detail.strip() if failure is not None else "",
            self._existing_of(probe),
        )
        existing = probe.existing if existing_choices.asks_for_choice(probe) else None
        action = existing_choices.set_up_action(existing.kind) if existing is not None else None
        self._set_up_allowed = probe.session is not None and failure is None and action != ExistingAction.CLEAN_ONLY
        match action:
            case ExistingAction.UPDATE_IN_PLACE:
                self._set("set_up_text", texts.update_in_place)
            case ExistingAction.SET_UP_AGAIN:
                self._set("set_up_text", texts.set_up_again)
            case _:
                self._set("set_up_text", texts.set_up)
        self._raise_check()

    def _existing_of(self, probe: MachineProbe) -> str:
        if not existing_choices.asks_for_choice(probe) or probe.existing is None:
            return ""
        return self._texts.existing_text(probe.existing, self._actions.this_build)

    def _show_check_texts(self, refusal: str, detail: str, existing: str) -> None:
        if self._set("refusal_text", refusal):
            self.changed("has_refusal")
        self._set("refusal_detail", detail)
        if self._set("existing_text", existing):
            self.changed("has_existing")

    def _forget_check(self) -> None:
        self._set("findings", ())
        self._show_check_texts("", "", "")
        self._set_up_allowed = False
        # Greyed out while the check runs, with its usual text rather than an empty button.
        self._set("set_up_text", self._texts.set_up)
        if self._clean is not None:
            self._clean.detach()
        self._set_clean(None)
        self._raise_check()

    def _set_clean(self, clean: CleanMachineViewModel | None) -> None:
        if self._set("clean", clean):
            self.changed("is_cleaning_first", "can_clean_first")

    def _raise_check(self) -> None:
        self.changed("can_set_up", "can_clean_first")
