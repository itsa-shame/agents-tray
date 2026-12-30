"""The machines' and folders' calls recorded and answered from what a test sets (the Windows client's tests'
FakeMachineActions.cs and the FakeFolderActions of its tests); runs answer when the test lets them."""

from __future__ import annotations

import asyncio
from collections.abc import Sequence
from dataclasses import dataclass, field, replace
from datetime import UTC, datetime

from agents_toolkit.events import Event
from agents_toolkit.protocol.models import (
    CleanData,
    FolderResolution,
    FolderState,
    HostKeyOffer,
    Machine,
    MachineProbe,
    MachineProgress,
    MachineRunOutcome,
    PublicKeyFile,
    RootAccess,
    SetupLogin,
    SetupRequest,
)

NOW = datetime(2026, 11, 17, 12, 0, 0, tzinfo=UTC)
THIS_BUILD = "0.10.0+abc1234"


async def settle() -> None:
    """Runs every task the view models started, and what those started, to its end (a failure fails the test)."""
    current = asyncio.current_task()
    while pending := [task for task in asyncio.all_tasks() if task is not current and not task.done()]:
        await asyncio.gather(*pending)


async def turn() -> None:
    """Lets the loop run what is ready (a run's answer set by the test) without waiting for open runs."""
    for _ in range(5):
        await asyncio.sleep(0)


def ok() -> MachineRunOutcome:
    return MachineRunOutcome(kept_packages=())


class FakeMachineActions:
    def __init__(self) -> None:
        self.offer = HostKeyOffer(
            address="203.0.113.10", port=22, trusted=False, key_type="ssh-ed25519", fingerprint="SHA256:abc"
        )
        self.trust_answers = True
        self.keys: tuple[PublicKeyFile, ...] = (
            PublicKeyFile(
                path="/home/user/.ssh/id_rsa.pub",
                type="ssh-rsa",
                fingerprint="SHA256:rsa",
                identity_file="/home/user/.ssh/id_rsa",
            ),
            PublicKeyFile(
                path="/home/user/.ssh/id_ed25519.pub",
                type="ssh-ed25519",
                fingerprint="SHA256:ed",
                identity_file="/home/user/.ssh/id_ed25519",
            ),
        )
        self.probe_answer = MachineProbe(
            session="session-1",
            os_name="Ubuntu 26.04 LTS",
            cpu="x86_64",
            root_access=RootAccess.SUDO_PASSWORD,
            free_megabytes=2048,
            systemd=True,
            missing_packages=("tmux",),
        )
        self.run: asyncio.Future[MachineRunOutcome] | None = None
        """What set_up, update and clean answer; a test sets its result (None: they answer at once, well)."""
        self.logins: list[SetupLogin] = []
        self.set_ups: list[tuple[str, str, SetupRequest]] = []
        self.cleans: list[tuple[str | None, str | None, CleanData]] = []
        self.updates: list[tuple[str, str]] = []
        self.ended: list[str] = []
        self.cancelled: list[str] = []
        self.removed: list[Machine] = []
        self.rename_error: str | None = None
        self.renamed: list[tuple[str, str]] = []
        self.opened_add = 0
        self.opened_clean: list[Machine] = []
        self._progress = Event[MachineProgress]()

    @property
    def this_build(self) -> str:
        return THIS_BUILD

    @property
    def progress(self) -> Event[MachineProgress]:
        return self._progress

    def report(self, progress: MachineProgress) -> None:
        self._progress.emit(progress)

    async def host_key(self, address: str, port: int) -> HostKeyOffer:
        return replace(self.offer, address=address, port=port)

    async def trust_host_key(self, address: str, port: int, fingerprint: str) -> HostKeyOffer:
        return replace(self.offer, trusted=self.trust_answers)

    async def public_keys(self) -> tuple[PublicKeyFile, ...]:
        return self.keys

    async def create_key(self) -> PublicKeyFile:
        return PublicKeyFile(
            path="/home/user/.ssh/id_ed25519_agents_toolkit.pub", type="ssh-ed25519", fingerprint="SHA256:new"
        )

    async def probe(self, login: SetupLogin) -> MachineProbe:
        self.logins.append(login)
        return self.probe_answer

    async def set_up(self, run: str, session: str, request: SetupRequest) -> MachineRunOutcome:
        self.set_ups.append((run, session, request))
        return await self._answer()

    async def update_machine(self, run: str, machine_id: str) -> MachineRunOutcome:
        self.updates.append((run, machine_id))
        return await self._answer()

    async def clean_machine(
        self, run: str, machine_id: str | None, session: str | None, data: CleanData
    ) -> MachineRunOutcome:
        self.cleans.append((machine_id, session, data))
        return await self._answer()

    async def cancel_run(self, run: str) -> bool:
        self.cancelled.append(run)
        return True

    def end_session(self, session: str) -> None:
        self.ended.append(session)

    async def rename_machine(self, machine_id: str, name: str) -> str | None:
        self.renamed.append((machine_id, name))
        return self.rename_error

    async def remove_machine(self, machine: Machine) -> None:
        self.removed.append(machine)

    async def pick_key_file(self) -> str | None:
        return "/home/user/.ssh/admin_key"

    def open_add_machine(self) -> None:
        self.opened_add += 1

    def open_clean(self, machine: Machine) -> None:
        self.opened_clean.append(machine)

    async def _answer(self) -> MachineRunOutcome:
        return await self.run if self.run is not None else ok()


@dataclass
class FakeFoldersActions:
    resolved: list[FolderResolution] = field(default_factory=list[FolderResolution])
    saved: list[tuple[str, ...]] = field(default_factory=list[tuple[str, ...]])
    mapped: list[str] = field(default_factory=list[str])
    unmapped: list[FolderState] = field(default_factory=list[FolderState])
    exchanged: list[FolderState] = field(default_factory=list[FolderState])
    opened: list[str | None] = field(default_factory=list[str | None])
    save_error: str | None = None

    async def map_folder(self, machine_id: str) -> None:
        self.mapped.append(machine_id)

    async def unmap_folder(self, folder: FolderState) -> None:
        self.unmapped.append(folder)

    async def set_folder_ignores(self, folder: FolderState, ignores: Sequence[str]) -> str | None:
        self.saved.append(tuple(ignores))
        return self.save_error

    async def resolve_folder(self, folder: FolderState, resolution: FolderResolution) -> None:
        self.resolved.append(resolution)

    async def exchange_folder(self, folder: FolderState) -> None:
        self.exchanged.append(folder)

    def open_folder(self, folder: str | None) -> None:
        self.opened.append(folder)
