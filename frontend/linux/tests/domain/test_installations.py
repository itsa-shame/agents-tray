"""Installs, version scans and switch plans (Domain.Tests/Installations/VersionsSnapshotTests.cs; the display case of
Core.Tests/Services/Installations/SwitchPlansTests.cs)."""

from __future__ import annotations

import dataclasses
from datetime import UTC, datetime, timedelta

from agents_toolkit.domain import config, installations, version_prefs
from agents_toolkit.domain.installations import UpdateOwner
from agents_toolkit.protocol.models import (
    AgentFeed,
    AgentInstall,
    AgentInstalls,
    AgentKind,
    AgentVersionPref,
    FreezeState,
    InstallMethod,
    SwitchPlanRemoveFiles,
    SwitchPlanRun,
    VersionsSnapshot,
)

NOW = datetime.fromtimestamp(1_794_917_000, tz=UTC)


def install(agent: AgentKind, method: InstallMethod, executable: str, version: str | None = None) -> AgentInstall:
    return AgentInstall(agent=agent, method=method, executable=executable, version=version, kept_versions=())


def test_applied_freezes_change_only_their_agents_and_keep_the_places() -> None:
    snapshot = VersionsSnapshot(
        installs=(),
        freezes={
            AgentKind.CLAUDE: FreezeState(is_frozen=True, places=("settings.json",)),
            AgentKind.ANTIGRAVITY: FreezeState(is_frozen=False, places=("~/.profile",)),
        },
    )

    applied = installations.with_freezes(snapshot, {AgentKind.ANTIGRAVITY: True, AgentKind.CODEX: True})

    assert installations.freeze_of(applied, AgentKind.ANTIGRAVITY).is_frozen
    assert installations.freeze_of(applied, AgentKind.ANTIGRAVITY).places == ("~/.profile",)
    assert installations.freeze_of(applied, AgentKind.CLAUDE).is_frozen
    assert installations.freeze_of(applied, AgentKind.CODEX).is_frozen
    assert not installations.freeze_of(snapshot, AgentKind.ANTIGRAVITY).is_frozen
    assert list(applied.freezes) == [AgentKind.CLAUDE, AgentKind.CODEX, AgentKind.ANTIGRAVITY]


def test_log_lines_name_every_install_or_say_not_installed() -> None:
    codex = install(AgentKind.CODEX, InstallMethod.NPM, "/usr/local/bin/codex", "0.172.0")
    snapshot = VersionsSnapshot(
        installs=(
            AgentInstalls(agent=AgentKind.CODEX, installs=(codex,), on_path=None),
            installations.no_installs(AgentKind.ANTIGRAVITY),
        ),
        freezes={},
    )

    assert installations.log_lines(snapshot) == (
        "codex: Npm 0.172.0 /usr/local/bin/codex",
        "antigravity: not installed",
    )


def test_the_command_line_shown_quotes_what_needs_it() -> None:
    plan = SwitchPlanRun(
        spec=installations.process_spec_of(
            "/bin/sh", "-c", "curl -fsSL https://chatgpt.com/codex/install.sh | sh -s -- --release 0.171.0"
        )
    )

    assert installations.run_display(plan) == (
        "/bin/sh -c 'curl -fsSL https://chatgpt.com/codex/install.sh | sh -s -- --release 0.171.0'"
    )
    assert installations.run_display(SwitchPlanRun(spec=installations.process_spec_of("npm", "", "it's"))) == (
        "npm '' 'it'\\''s'"
    )
    removed = SwitchPlanRemoveFiles(paths=("/home/user/.local/bin/claude", "/home/user/.local/share/claude"))
    assert installations.remove_files_display(removed) == "/home/user/.local/bin/claude, /home/user/.local/share/claude"


def test_the_default_install_is_the_own_installer_s_else_the_one_on_path_else_the_first() -> None:
    npm = install(AgentKind.CLAUDE, InstallMethod.NPM, "/usr/local/bin/claude")
    brew = install(AgentKind.CLAUDE, InstallMethod.HOMEBREW, "/home/linuxbrew/.linuxbrew/bin/claude")
    native = install(AgentKind.CLAUDE, InstallMethod.NATIVE, "/home/user/.local/bin/claude")

    with_native = AgentInstalls(agent=AgentKind.CLAUDE, installs=(npm, brew, native), on_path=brew.executable)
    on_path = AgentInstalls(agent=AgentKind.CLAUDE, installs=(npm, brew), on_path=brew.executable + "/")
    first = AgentInstalls(agent=AgentKind.CLAUDE, installs=(npm, brew), on_path=None)

    assert installations.default_install(with_native) == native
    assert installations.default_install(on_path) == brew
    assert installations.default_install(first) == npm
    assert installations.default_install(installations.no_installs(AgentKind.CLAUDE)) is None


def test_the_chosen_install_while_it_exists_else_the_default() -> None:
    npm = install(AgentKind.CLAUDE, InstallMethod.NPM, "/usr/local/bin/claude")
    native = install(AgentKind.CLAUDE, InstallMethod.NATIVE, "/home/user/.local/bin/claude")
    found = AgentInstalls(agent=AgentKind.CLAUDE, installs=(npm, native), on_path=None)
    defaults = config.defaults("/home/user")
    chose_npm = dataclasses.replace(
        defaults,
        versions=version_prefs.with_pref(defaults.versions, AgentKind.CLAUDE, AgentVersionPref(install=npm.executable)),
    )
    chose_gone = dataclasses.replace(
        defaults,
        versions=version_prefs.with_pref(defaults.versions, AgentKind.CLAUDE, AgentVersionPref(install="/opt/claude")),
    )

    assert installations.chosen(found, chose_npm) == npm
    assert installations.chosen(found, chose_gone) == native
    assert installations.find(found, "/USR/local/bin/claude") is None
    assert installations.find(found, None) is None


def test_who_updates_an_install() -> None:
    assert installations.updates(install(AgentKind.CLAUDE, InstallMethod.NATIVE, "x")) == UpdateOwner.AGENT
    assert installations.updates(install(AgentKind.CLAUDE, InstallMethod.OTHER, "x")) == UpdateOwner.USER
    assert installations.updates(install(AgentKind.CODEX, InstallMethod.NPM, "x")) == UpdateOwner.USER
    assert installations.updates(install(AgentKind.CODEX, InstallMethod.HOMEBREW, "x")) == UpdateOwner.PACKAGE_MANAGER
    assert (
        installations.updates(install(AgentKind.ANTIGRAVITY, InstallMethod.SYSTEM_PACKAGE, "x"))
        == UpdateOwner.PACKAGE_MANAGER
    )


def test_a_feed_is_fresh_for_an_hour_and_a_snapshot_lists_missing_agents_as_none() -> None:
    feed = AgentFeed(agent=AgentKind.CODEX, list=installations.EMPTY_VERSION_LIST, fetched_at=NOW)

    assert installations.is_fresh(feed, NOW + timedelta(minutes=59))
    assert not installations.is_fresh(feed, NOW + timedelta(hours=1))
    assert installations.installs_for(installations.EMPTY_SNAPSHOT, AgentKind.CODEX) == installations.no_installs(
        AgentKind.CODEX
    )
    assert installations.freeze_of(installations.EMPTY_SNAPSHOT, AgentKind.CODEX) == FreezeState(
        is_frozen=False, places=()
    )
