"""The agent versions page (UI/Components/Settings/Helpers/VersionsPage.cs).

A table of the agent's installs (the tray's one with the radio, PATH's marked), the versions the selected install can
move to (the feed's, the ones on disk, the installed one), what a switch would run or why it cannot, the freeze with
what it writes, and a warning when a frozen agent moved on anyway.
"""

from __future__ import annotations

from collections.abc import Callable
from dataclasses import dataclass

from agents_tray.domain import installations, semver
from agents_tray.domain.installations import UpdateOwner
from agents_tray.domain.semver import SemanticVersion
from agents_tray.presentation.settings.versions_models import (
    FeedView,
    InstallLine,
    InstallOption,
    VersionChoice,
    VersionsPageInput,
    VersionsPageModel,
    VersionsPageView,
)
from agents_tray.presentation.texts import Texts
from agents_tray.protocol.models import (
    AgentInstall,
    AgentInstalls,
    InstallMethod,
    SwitchPlan,
    SwitchPlanRemoveFiles,
    SwitchPlanReplaceAgy,
    SwitchPlanRun,
    SwitchPlanUnsupported,
    VersionList,
)

_NEW_LINE = "\n"  # Environment.NewLine where the client runs


@dataclass(frozen=True, slots=True)
class _InstallPick:
    options: tuple[InstallOption, ...]
    method: InstallMethod | None
    can_install: bool
    help: str


_NO_INSTALL = _InstallPick((), None, False, "")


@dataclass(frozen=True, slots=True)
class _Drift:
    text: str
    pinned: str | None
    now: str | None


_NO_DRIFT = _Drift("", None, None)


def build(page: VersionsPageInput) -> VersionsPageModel:
    t = page.t
    installs = page.installs
    saved = installations.find(installs, page.saved.install) or installations.default_install(installs)
    tray = installations.find(installs, page.draft_install) or saved
    selected = installations.find(installs, page.switch_install) or tray
    lines = tuple(
        InstallLine(
            executable=install.executable,
            method=t.method_name(install.method),
            version=install.version or "?",
            is_tray=install == tray,
            is_on_path=installs.on_path is not None and installations.same_path(installs.on_path, install.executable),
            is_selected=install == selected,
        )
        for install in installs.installs
    )

    choices = _choices(selected, page.feed.feed.list if page.feed.feed is not None else None, t)
    if any(choice.version == page.target for choice in choices):
        target = page.target
    elif selected is not None and selected.version is not None:
        target = selected.version
    else:
        target = choices[0].version if choices else None
    can_switch, switch_help = _switch(selected, target, page.plan, t)
    frozen = page.draft_freeze if page.draft_freeze is not None else page.freeze.is_frozen
    drift = _drift(page, tray)
    install = _install(page) if installations.is_empty(installs) else _NO_INSTALL
    can_uninstall, uninstall_help = _uninstall(selected, page.uninstall_plan, t)
    places = page.freeze.places
    view = VersionsPageView(
        has_installs=not installations.is_empty(installs),
        feed_status=_feed_status(page.feed, t),
        is_feed_error=page.feed.error is not None,
        can_switch=can_switch,
        switch_help=switch_help,
        show_still_updating=can_switch
        and selected is not None
        and installations.updates(selected) == UpdateOwner.AGENT
        and not frozen,
        freeze_checked=frozen,
        can_freeze=len(places) > 0,
        freeze_help=t.freeze_help(page.agent, places) if places or not installations.is_empty(installs) else "",
        freeze_places=_NEW_LINE.join(places),
        updates_note=_updates_note(tray, installs, t),
        drift_text=drift.text,
        switch_back_text=t.format_with(t.switch_back, drift.pinned) if drift.pinned is not None else "",
        keep_text=t.format_with(t.keep_version, drift.now) if drift.now is not None else "",
        can_switch_back=_can_switch_back(page, drift, tray),
        can_install=install.can_install,
        install_help=install.help,
        can_uninstall=can_uninstall,
        uninstall_help=uninstall_help,
    )
    return VersionsPageModel(
        lines=lines,
        choices=choices,
        target=target,
        tray=tray,
        selected=selected,
        view=view,
        install_options=install.options,
        install_method=install.method,
    )


def _can_switch_back(page: VersionsPageInput, drift: _Drift, tray: AgentInstall | None) -> bool:
    if drift.pinned is None or tray is None:
        return False
    plan = page.plan(tray, drift.pinned)
    return plan is not None and not isinstance(plan, SwitchPlanUnsupported)


def _uninstall(
    install: AgentInstall | None, plan: Callable[[AgentInstall], SwitchPlan | None] | None, t: Texts
) -> tuple[bool, str]:
    """Whether the selected install can be removed, and the line saying what that runs or removes, or why it cannot."""
    if install is None or plan is None:
        return False, ""
    match plan(install):
        case SwitchPlanRun() as run:
            return True, t.format_with(t.uninstall_command_help, installations.run_display(run))
        case SwitchPlanRemoveFiles() as remove:
            return True, t.format_with(t.uninstall_removes_help, installations.remove_files_display(remove))
        case SwitchPlanUnsupported() as blocked:
            return False, t.uninstall_block_text(blocked.reason, blocked.tool)
        case _:
            return False, ""


def _install(page: VersionsPageInput) -> _InstallPick:
    """An agent without installs: the methods to install it with (its own installer marked as recommended), the picked
    one (else the first), and the line under them: the command it runs in a terminal, or why it cannot."""
    methods = page.install_methods
    plan = page.install_plan
    if not methods or plan is None:
        return _NO_INSTALL
    t = page.t
    options = tuple(
        InstallOption(
            method=method,
            text=t.format_with(t.install_recommended, t.method_name(method)) if index == 0 else t.method_name(method),
        )
        for index, method in enumerate(methods)
    )
    chosen = page.install_choice
    picked = chosen if chosen is not None and chosen in methods else methods[0]
    match plan(picked):
        case SwitchPlanRun() as run:
            return _InstallPick(
                options, picked, True, t.format_with(t.install_command_help, installations.run_display(run))
            )
        case SwitchPlanUnsupported() as blocked:
            return _InstallPick(options, picked, False, t.switch_block_text(blocked.reason, blocked.tool))
        case _:
            return _InstallPick(options, picked, False, "")


def _choices(install: AgentInstall | None, feed: VersionList | None, t: Texts) -> tuple[VersionChoice, ...]:
    """The feed's versions, the ones kept on disk and the installed one, newest first; the installed and kept ones say
    so."""
    if install is None:
        return ()
    texts: list[str] = [
        *(feed.versions if feed is not None else ()),
        *install.kept_versions,
        *((install.version,) if install.version is not None else ()),
    ]
    parsed: list[SemanticVersion] = []
    for text in texts:
        version = semver.parse(text)
        if version is not None and version not in parsed:
            parsed.append(version)
    ordered = [str(version) for version in sorted(parsed, reverse=True)]
    return tuple(VersionChoice(version=version, text=_choice_text(version, install, t)) for version in ordered)


def _choice_text(version: str, install: AgentInstall, t: Texts) -> str:
    if version == install.version:
        return t.format_with(t.version_installed, version)
    if version in install.kept_versions:
        return t.format_with(t.version_on_disk, version)
    return version


def _switch(
    install: AgentInstall | None,
    target: str | None,
    plan: Callable[[AgentInstall, str], SwitchPlan | None],
    t: Texts,
) -> tuple[bool, str]:
    """Whether a switch can start, and the line under the select: the command, the binary swap, or why not."""
    if install is None or target is None:
        return False, ""
    same = target == install.version
    planned = plan(install, target)
    if isinstance(planned, SwitchPlanUnsupported):
        return False, t.switch_block_text(planned.reason, planned.tool)
    if same:
        return False, ""
    match planned:
        case SwitchPlanRun() as run:
            return True, t.format_with(t.switch_command_help, installations.run_display(run))
        case SwitchPlanReplaceAgy() as replace:
            return True, t.format_with(t.switch_agy_help, replace.executable)
        case _:
            return False, ""


def _feed_status(feed: FeedView, t: Texts) -> str:
    if feed.loading:
        return t.feed_loading
    if feed.error is not None:
        return t.format_with(t.feed_error, feed.error)
    fetched = feed.feed
    if fetched is None:
        return ""
    parts: list[str] = []
    if fetched.list.latest is not None:
        parts.append(t.format_with(t.feed_latest, fetched.list.latest))
    if fetched.list.stable is not None:
        parts.append(t.format_with(t.feed_stable, fetched.list.stable))
    parts.append(t.format_with(t.feed_checked, fetched.fetched_at.astimezone().strftime("%H:%M")))
    return " · ".join(parts)


def _updates_note(tray: AgentInstall | None, installs: AgentInstalls, t: Texts) -> str:
    """Who updates the tray's install when nobody freezes it, and the Codex daemon that updates itself."""
    notes: list[str] = []
    owner = installations.updates(tray) if tray is not None else None
    if tray is not None and owner == UpdateOwner.PACKAGE_MANAGER:
        notes.append(t.format_with(t.updated_by_package_manager, t.method_name(tray.method)))
    elif owner == UpdateOwner.USER:
        notes.append(t.updated_by_user)
    if installs.daemon_version is not None:
        notes.append(t.format_with(t.codex_daemon, installs.daemon_version))
    return " ".join(notes)


def _drift(page: VersionsPageInput, tray: AgentInstall | None) -> _Drift:
    """A frozen agent whose tray install is not at the version it was frozen at."""
    pinned = page.saved.pinned
    now = tray.version if tray is not None else None
    if not page.freeze.is_frozen or pinned is None or now is None or now == pinned:
        return _NO_DRIFT
    return _Drift(page.t.format_with(page.t.frozen_drift, pinned, now), pinned, now)
