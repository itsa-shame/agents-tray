"""The Add subscription window's records (the Windows client's Components/Subscriptions/Models and ViewModels:
AddSubscriptionStep.cs, SubscriptionForm.cs, MachineFacts.cs, WizardStepItem.cs, MachineOption.cs, MethodOption.cs).

Rows are values without commands: a row's control calls the view model's method named on its class with the row's
value. Their ids are the Windows client's (docs/testing/harness/ui-ids.md), so the e2e specs find the same controls.
"""

from __future__ import annotations

import enum
from dataclasses import dataclass

from agents_toolkit.presentation.machines.models import AddMachineStep, csharp_name
from agents_toolkit.protocol.models import InstallMethod, Machine, SessionsSnapshot


class AddSubscriptionStep(enum.Enum):
    """The window's steps, in order; the value is the step's C# name (`add-subscription-step:<value>`). A path shows
    some of them: the machine, then the agent's install where it is missing, or Add machine's five steps for a new
    server, then the subscription."""

    MACHINE = "Machine"
    AGENT = "Agent"
    SERVER = "Server"
    HOST_KEY = "HostKey"
    ACCESS = "Access"
    CHECK = "Check"
    INSTALL = "Install"
    SUBSCRIPTION = "Subscription"

    @staticmethod
    def of(step: AddMachineStep) -> AddSubscriptionStep:
        """Add machine's step as this window's."""
        return {
            AddMachineStep.SERVER: AddSubscriptionStep.SERVER,
            AddMachineStep.HOST_KEY: AddSubscriptionStep.HOST_KEY,
            AddMachineStep.ACCESS: AddSubscriptionStep.ACCESS,
            AddMachineStep.CHECK: AddSubscriptionStep.CHECK,
            AddMachineStep.INSTALL: AddSubscriptionStep.INSTALL,
        }[step]


class SubscriptionForm(enum.Enum):
    """What the Subscription step shows for the agent on the chosen machine."""

    WAITING = "waiting"
    """The machine is not ready yet (a server connecting, its scan not read): a wait."""
    FOLDER = "folder"
    """Claude, or Codex or Antigravity signed in there: another subscription with a folder of its own."""
    SIGN_IN = "signIn"
    """Codex or Antigravity not signed in there: the main subscription's sign-in in a terminal."""
    BROWSER = "browser"
    """A subscription of this computer was added: its browser profile (docs/chrome-profiles/PLAN.md)."""


@dataclass(frozen=True, slots=True)
class MachineFacts:
    """What the window knows of the machines, as the shell last had it: the machines (`machines.list` /
    `machines.changed`, this computer first) and the last scan (agents installed and signed in, here and on each
    connected server)."""

    machines: tuple[Machine, ...] = ()
    scan: SessionsSnapshot | None = None


NO_FACTS = MachineFacts()


@dataclass(frozen=True, slots=True)
class WizardStepItem:
    """A step in the window's header: its place on the path and name, the current one strong, the done ones ticked."""

    step: AddSubscriptionStep
    position: int
    name: str
    is_current: bool
    is_done: bool

    @property
    def number(self) -> str:
        return str(self.position)

    @property
    def is_ahead(self) -> bool:
        return not self.is_current and not self.is_done

    @property
    def id(self) -> str:
        return "add-subscription-step:" + self.step.value


NEW_SERVER = "+new"
"""The value of "A new server…": never a machine's id (an id has no "+")."""


@dataclass(frozen=True, slots=True)
class MachineOption:
    """A machine the Machine step offers (its choice: choose_machine(value)): this computer (`local`), a stored server,
    or a new server; a server that is not connected cannot be chosen and says why in `detail`."""

    value: str
    text: str
    detail: str
    is_checked: bool
    is_enabled: bool

    @property
    def id(self) -> str:
        return "add-subscription-new-server" if self.value == NEW_SERVER else "add-subscription-machine:" + self.value


@dataclass(frozen=True, slots=True)
class MethodOption:
    """A method the Install step offers to install the agent with (its choice: choose_method(method)); the first one is
    the agent's own installer."""

    method: InstallMethod
    text: str
    is_checked: bool

    @property
    def id(self) -> str:
        return "add-subscription-method:" + csharp_name(self.method.value)
