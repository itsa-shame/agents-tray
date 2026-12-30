"""The machines' screens' records and rows (the Windows client's Components/Machines/Models: AddMachineStep.cs,
ExistingAction.cs, ProbeFinding.cs, RunStep.cs; ViewModels: AddStepItem.cs, AgentChoice.cs, MachineRow.cs, FolderRow.cs,
RunStepRow.cs).

Rows are values without commands, as the settings' rows are here: a row's control calls the view model's method named
on its class with the row's key. Their ids are the Windows client's (docs/testing/harness/ui-ids.md), so the e2e specs
find the same controls: an enum's C# name where an id carries one (`add-machine-agent:Codex`, `agent:Codex`).
"""

from __future__ import annotations

import enum
from collections.abc import Callable
from dataclasses import dataclass, replace

from agents_toolkit.presentation.settings.editors import RenameEditor
from agents_toolkit.presentation.state_level import StateLevel
from agents_toolkit.protocol.models import AgentKind, Machine, MachineProgress, SetupFailure, SetupStep, StepState


def csharp_name(value: str) -> str:
    """An enum's C# name from its wire value (`codex` → `Codex`, `gitMissing` → `GitMissing`)."""
    return value[:1].upper() + value[1:]


class AddMachineStep(enum.IntEnum):
    """The Add machine window's steps, in order (docs/remote-agents/ui.md, Add machine)."""

    SERVER = 0
    """Address, port, login and how it signs in."""
    HOST_KEY = 1
    """The server's host key, shown for the user to confirm."""
    ACCESS = 2
    """The name in the tray, the key the agents' account gets, the agents to install, decision 22's note."""
    CHECK = 3
    """The probe's findings, a refusal, or a server part there already (decision 20)."""
    INSTALL = 4
    """The setup's steps as they run; how it ended."""


class ExistingAction(enum.Enum):
    """What the existing-install choice offers besides Clean first (decision 20)."""

    UPDATE_IN_PLACE = "updateInPlace"
    """This install's part of an older build: a setup through the session updates it in place."""
    SET_UP_AGAIN = "setUpAgain"
    """This install's part of this build, or one left half-way: a setup through the session repairs it."""
    CLEAN_ONLY = "cleanOnly"
    """Another install's, a broken one, or a newer build: only a clean helps."""


@dataclass(frozen=True, slots=True)
class ProbeFinding:
    """A line of a probe's findings: what ("System:") and what was found ("Ubuntu 26.04 LTS (x86_64)")."""

    label: str
    value: str


@dataclass(frozen=True, slots=True)
class RunStep:
    """One step of a setup, an update or a clean as the run's list shows it: planned (no state yet), then as
    `machines.progress` reported it, with the lines it printed (the last MAX_LINES)."""

    MAX_LINES = 400
    """The output kept per step: enough for apt's and an installer's last screen."""

    step: SetupStep
    agent: AgentKind | None
    state: StepState | None = None
    output: tuple[str, ...] = ()
    failure: SetupFailure | None = None

    def is_step(self, step: SetupStep, agent: AgentKind | None) -> bool:
        return self.step == step and (step != SetupStep.AGENT or self.agent == agent)

    def with_progress(self, progress: MachineProgress) -> RunStep:
        """This step with a progress report applied: its state, a line added, its failure (C#'s With)."""
        output = (*self.output, progress.output) if progress.output else self.output
        if len(output) > RunStep.MAX_LINES:
            output = output[len(output) - RunStep.MAX_LINES :]
        failure = progress.failure if progress.failure is not None else self.failure
        return replace(self, state=progress.state, output=output, failure=failure)


@dataclass(frozen=True, slots=True)
class AddStepItem:
    """A step in the Add machine window's header: its number and name, the current one strong, the done ones checked."""

    step: AddMachineStep
    name: str
    is_current: bool
    is_done: bool

    @property
    def number(self) -> str:
        return str(int(self.step) + 1)

    @property
    def is_ahead(self) -> bool:
        return not self.is_current and not self.is_done


@dataclass(frozen=True, slots=True)
class AgentChoice:
    """An agent the Add machine window can install on the server: a check box (its toggle: toggle_agent(agent)).
    is_locked: the agent another flow needs (Add subscription's), ticked and not to be unticked."""

    agent: AgentKind
    name: str
    is_checked: bool
    is_locked: bool = False

    @property
    def id(self) -> str:
        return "add-machine-agent:" + csharp_name(self.agent.value)

    @property
    def is_enabled(self) -> bool:
        return not self.is_locked


@dataclass(frozen=True, slots=True)
class AddMachineEmbedding:
    """Add machine's steps inside another flow (the Add subscription window, docs/remote-agents/ui.md; the Windows
    client's AddMachineEmbedding.cs): the host draws the step header, Back on the first step leaves the steps (`leave`),
    a set-up server goes on with Next (`go_on`, the server as stored), and `required_agent` stays ticked."""

    required_agent: AgentKind
    leave: Callable[[], None]
    go_on: Callable[[Machine], None]


@dataclass(frozen=True, slots=True)
class MachineRow:
    """A row of the machines table: this computer first, then each server with its address and how its link stands; a
    click selects it (select(id)), a double click on a server's name renames it in place (start_rename(id)): only the
    renamed row holds the editor, as the subscriptions table does."""

    id: str
    name: str
    address: str
    state: str
    level: StateLevel
    is_selected: bool
    is_editing: bool
    editor: RenameEditor | None = None

    @property
    def is_shown(self) -> bool:
        return not self.is_editing

    @property
    def row_id(self) -> str:
        return "machine:" + self.id


@dataclass(frozen=True, slots=True)
class FolderRow:
    """A row of a server's folders: the local folder, its copy there, the state in a few words; a click selects it
    (select_folder(local_folder))."""

    local_folder: str
    server_folder: str
    state: str
    level: StateLevel
    is_selected: bool

    @property
    def row_id(self) -> str:
        return "folder:" + self.local_folder


@dataclass(frozen=True, slots=True)
class RunStepRow:
    """A step of a run as its list draws it: its name, its state (a mark: waiting, running, done, skipped, unavailable,
    failed), a note for a skipped or unavailable one; `key` names it for the test engine (`run-step:<key>`)."""

    key: str
    name: str
    state: StepState | None
    note: str
    is_current: bool

    @property
    def is_waiting(self) -> bool:
        return self.state is None

    @property
    def is_running(self) -> bool:
        return self.state == StepState.RUNNING

    @property
    def is_done(self) -> bool:
        return self.state == StepState.DONE

    @property
    def is_passed(self) -> bool:
        return self.state in (StepState.SKIPPED, StepState.UNAVAILABLE)

    @property
    def is_failed(self) -> bool:
        return self.state == StepState.FAILED

    @property
    def has_note(self) -> bool:
        return len(self.note) > 0

    @staticmethod
    def key_of(step: RunStep) -> str:
        """ "agent:Codex", "packages": the step, and an agent's step its agent."""
        name = step.step.value
        return f"{name}:{csharp_name(step.agent.value)}" if step.agent is not None else name
