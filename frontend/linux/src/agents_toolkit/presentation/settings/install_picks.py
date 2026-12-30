"""Installing an agent that a machine lacks (Settings › Installations, the Add subscription window; the Windows client's
Components/Settings/Helpers/InstallPicks.cs): the methods to install it with (its own installer first, marked as
recommended), the picked one (else the first), and the line under them: the command it runs in a terminal, or why it
cannot."""

from __future__ import annotations

from collections.abc import Callable, Sequence
from dataclasses import dataclass

from agents_toolkit.domain import installations
from agents_toolkit.presentation.settings.versions_models import InstallOption
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import InstallMethod, SwitchPlan, SwitchPlanRun, SwitchPlanUnsupported


@dataclass(frozen=True, slots=True)
class InstallPick:
    """An install to start: the methods offered, the picked one, whether it can run, and what it runs or why not."""

    options: tuple[InstallOption, ...]
    method: InstallMethod | None
    can_install: bool
    help: str


NO_INSTALL = InstallPick((), None, False, "")


def pick(
    methods: Sequence[InstallMethod] | None,
    choice: InstallMethod | None,
    plan: Callable[[InstallMethod], SwitchPlan | None] | None,
    t: Texts,
) -> InstallPick:
    """methods: the methods the backend offers (None while it has not said); choice: the method the person picked;
    plan: a method's plan once the backend made it (None while it is on its way)."""
    if not methods or plan is None:
        return NO_INSTALL
    options = tuple(
        InstallOption(
            method=method,
            text=t.format_with(t.install_recommended, t.method_name(method)) if index == 0 else t.method_name(method),
        )
        for index, method in enumerate(methods)
    )
    picked = choice if choice is not None and choice in methods else methods[0]
    match plan(picked):
        case SwitchPlanRun() as run:
            command = t.format_with(t.install_command_help, installations.run_display(run))
            return InstallPick(options, picked, True, command)
        case SwitchPlanUnsupported() as blocked:
            return InstallPick(options, picked, False, t.switch_block_text(blocked.reason, blocked.tool))
        case _:
            return InstallPick(options, picked, False, "")
