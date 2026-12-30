"""What the machines' screens ask of the shell (the Windows client's
Components/Machines/ViewModels/IMachinesActions.cs): the calls of adding, updating and cleaning a server over the
backend's `machines.*`, which raise the backend's `BackendError` for the screen to word, the dialogs and pickers, and
the runs' progress. Implemented by presentation.shell.agent_actions.AgentActions; called and raised on the main loop.

C#'s names that would meet the settings' own in one class get the machine's: RenameAsync is `rename_machine`,
RemoveAsync `remove_machine`, UpdateAsync `update_machine`, CleanAsync `clean_machine`, CancelAsync `cancel_run`.
"""

from __future__ import annotations

from typing import Protocol

from agents_toolkit.events import Event
from agents_toolkit.protocol.models import (
    CleanData,
    HostKeyOffer,
    Machine,
    MachineProbe,
    MachineProgress,
    MachineRunOutcome,
    PublicKeyFile,
    SetupLogin,
    SetupRequest,
)


class MachinesActions(Protocol):
    @property
    def this_build(self) -> str:
        """This tray's build (`<Version>+<commit>`): what an update puts on a server."""
        ...

    @property
    def progress(self) -> Event[MachineProgress]:
        """A step of some run as it goes (`machines.progress`); a screen keeps the reports of its own run."""
        ...

    async def host_key(self, address: str, port: int) -> HostKeyOffer: ...

    async def trust_host_key(self, address: str, port: int, fingerprint: str) -> HostKeyOffer: ...

    async def public_keys(self) -> tuple[PublicKeyFile, ...]: ...

    async def create_key(self) -> PublicKeyFile: ...

    async def probe(self, login: SetupLogin) -> MachineProbe:
        """The probe with the setup login, whose password lives for this call only."""
        ...

    async def set_up(self, run: str, session: str, request: SetupRequest) -> MachineRunOutcome: ...

    async def update_machine(self, run: str, machine_id: str) -> MachineRunOutcome: ...

    async def clean_machine(
        self, run: str, machine_id: str | None, session: str | None, data: CleanData
    ) -> MachineRunOutcome: ...

    async def cancel_run(self, run: str) -> bool:
        """Cancels a run; False when none was (it ended, or the backend could not be asked: logged)."""
        ...

    def end_session(self, session: str) -> None:
        """The setup session is not needed any more (the window closed): its password is forgotten."""
        ...

    async def rename_machine(self, machine_id: str, name: str) -> str | None:
        """Renames a stored server; the error text, or None when it was renamed."""
        ...

    async def remove_machine(self, machine: Machine) -> None:
        """After a question, forgets a stored server here (nothing on it changes)."""
        ...

    async def pick_key_file(self) -> str | None:
        """A private key file the user picks; None when they cancel."""
        ...

    def open_add_machine(self) -> None:
        """The Add machine window (opened, or brought forward)."""
        ...

    def open_clean(self, machine: Machine) -> None:
        """The Clean window of a stored server."""
        ...
