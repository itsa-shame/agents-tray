"""Decision 20 of docs/remote-agents/PLAN.md: what Add machine offers for a server part that is there already (the
Windows client's Components/Machines/Helpers/ExistingInstallChoices.cs). This install's part of an older build is
updated in place (a setup through the session); this install's of this build, or one a setup or clean left half-way,
is set up again; another install's, a broken one and a newer build than this tray are cleaned first. Clean is always
offered."""

from __future__ import annotations

from agents_toolkit.presentation.machines.models import ExistingAction
from agents_toolkit.protocol.models import ExistingInstallKind, MachineProbe


def set_up_action(kind: ExistingInstallKind) -> ExistingAction:
    if kind == ExistingInstallKind.OLDER:
        return ExistingAction.UPDATE_IN_PLACE
    if kind in (ExistingInstallKind.CURRENT, ExistingInstallKind.INCOMPLETE):
        return ExistingAction.SET_UP_AGAIN
    return ExistingAction.CLEAN_ONLY


def asks_for_choice(probe: MachineProbe) -> bool:
    """Whether the probe leaves a choice to the user (a part there), or only a refusal or a clear way on."""
    return probe.existing is not None and probe.session is not None
