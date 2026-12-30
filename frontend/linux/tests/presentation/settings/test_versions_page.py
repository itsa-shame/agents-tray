"""The agent versions page (UI.Tests/Components/Settings/VersionsPageTests.cs)."""

from __future__ import annotations

import dataclasses
from datetime import UTC, datetime

from agents_toolkit.domain import installations, version_prefs
from agents_toolkit.presentation.settings import versions_page
from agents_toolkit.presentation.settings.versions_models import (
    NO_FEED,
    FeedView,
    InstallLine,
    InstallOption,
    VersionsPageInput,
)
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import (
    AgentFeed,
    AgentInstall,
    AgentInstalls,
    AgentKind,
    AgentVersionPref,
    FreezeState,
    InstallMethod,
    Language,
    SwitchBlock,
    SwitchPlan,
    SwitchPlanRemoveFiles,
    SwitchPlanUnsupported,
    VersionList,
)
from presentation.settings import plans

NATIVE_EXE = "/home/user/.local/bin/claude"
NPM_EXE = "/usr/local/bin/claude"
T = texts_for(Language.EN)

NATIVE = AgentInstall(
    agent=AgentKind.CLAUDE,
    method=InstallMethod.NATIVE,
    executable=NATIVE_EXE,
    version="2.1.332",
    kept_versions=("2.1.332", "2.1.331"),
)
NPM = AgentInstall(
    agent=AgentKind.CLAUDE,
    method=InstallMethod.NPM,
    executable=NPM_EXE,
    version="2.1.300",
    kept_versions=(),
    package_id="@anthropic-ai/claude-code",
)
BREW = AgentInstall(
    agent=AgentKind.CLAUDE,
    method=InstallMethod.HOMEBREW,
    executable="/opt/homebrew/bin/claude",
    version="2.1.326",
    kept_versions=(),
    package_id="claude-code",
)
BOTH = AgentInstalls(agent=AgentKind.CLAUDE, installs=(NATIVE, NPM), on_path=NPM_EXE)
FEED = AgentFeed(
    agent=AgentKind.CLAUDE,
    list=VersionList(versions=("2.1.332", "2.1.330", "2.1.326"), latest="2.1.332", stable="2.1.326"),
    fetched_at=datetime(2026, 11, 28, 12, 0, 0, tzinfo=UTC),
)


def page_input() -> VersionsPageInput:
    return VersionsPageInput(
        agent=AgentKind.CLAUDE,
        installs=BOTH,
        freeze=FreezeState(is_frozen=False, places=("/home/user/.claude/settings.json",)),
        saved=version_prefs.NONE_PREF,
        draft_install=None,
        draft_freeze=None,
        switch_install=None,
        target=None,
        feed=FeedView(feed=FEED, loading=False, error=None),
        plan=plans.switch_on_linux(lambda _: "/usr/bin/npm"),
        t=T,
    )


def not_installed() -> VersionsPageInput:
    """Claude on macOS with curl, bash and npm found, but no Homebrew."""

    def find_tool(tool: str) -> str | None:
        if tool == "brew":
            return None
        return f"/bin/{tool}" if tool in ("bash", "sh") else f"/usr/bin/{tool}"

    return dataclasses.replace(
        page_input(),
        installs=AgentInstalls(agent=AgentKind.CLAUDE, installs=(), on_path=None),
        install_methods=plans.CLAUDE_METHODS_ON_MACOS,
        install_plan=plans.claude_install_on_macos(find_tool),
    )


def test_rows_mark_the_tray_s_install_and_the_one_on_path() -> None:
    page = versions_page.build(page_input())

    assert page.lines == (
        InstallLine(
            executable=NATIVE_EXE,
            method="native installer",
            version="2.1.332",
            is_tray=True,
            is_on_path=False,
            is_selected=True,
        ),
        InstallLine(
            executable=NPM_EXE, method="npm", version="2.1.300", is_tray=False, is_on_path=True, is_selected=False
        ),
    )


def test_a_drafted_install_takes_the_radio_and_a_selected_row_takes_the_switch() -> None:
    page = versions_page.build(dataclasses.replace(page_input(), draft_install=NPM_EXE, switch_install=NATIVE_EXE))

    assert page.tray == NPM
    assert page.selected == NATIVE
    assert [line.is_tray for line in page.lines] == [False, True]


def test_versions_join_the_feed_and_the_disk_and_say_which_is_installed() -> None:
    page = versions_page.build(page_input())

    assert [choice.text for choice in page.choices] == [
        "2.1.332 (installed)",
        "2.1.331 (on disk)",
        "2.1.330",
        "2.1.326",
    ]
    assert page.target == "2.1.332"
    assert not page.view.can_switch
    checked = FEED.fetched_at.astimezone().strftime("%H:%M")
    assert page.view.feed_status == f"latest 2.1.332 · stable 2.1.326 · checked {checked}"


def test_picking_another_version_shows_the_command_and_warns_while_updates_are_on() -> None:
    page = versions_page.build(dataclasses.replace(page_input(), target="2.1.330"))

    assert page.view.can_switch
    assert page.view.switch_help == f"Opens a terminal running: {NATIVE_EXE} install 2.1.330"
    assert page.view.show_still_updating
    frozen = versions_page.build(dataclasses.replace(page_input(), target="2.1.330", draft_freeze=True))
    assert not frozen.view.show_still_updating


def test_an_install_that_cannot_switch_says_why_even_on_its_own_version() -> None:
    brew_only = AgentInstalls(agent=AgentKind.CLAUDE, installs=(BREW,), on_path=None)

    page = versions_page.build(dataclasses.replace(page_input(), installs=brew_only))

    assert not page.view.can_switch
    assert page.view.switch_help.startswith("Homebrew keeps only the newest version")
    assert page.view.updates_note == "Homebrew updates this install only when you run it."


def test_a_frozen_agent_that_moved_on_offers_to_go_back_or_keep_the_new_version() -> None:
    frozen = FreezeState(is_frozen=True, places=("/home/user/.claude/settings.json",))

    page = versions_page.build(
        dataclasses.replace(page_input(), freeze=frozen, saved=AgentVersionPref(install=None, pinned="2.1.330"))
    )

    assert page.view.drift_text == "Frozen at 2.1.330, but 2.1.332 is installed now."
    assert (page.view.switch_back_text, page.view.keep_text, page.view.can_switch_back) == (
        "Switch back to 2.1.330",
        "Keep 2.1.332",
        True,
    )
    assert page.view.freeze_checked
    assert "DISABLE_AUTOUPDATER=1" in page.view.freeze_help


def test_feed_loading_and_errors_are_said() -> None:
    loading = versions_page.build(dataclasses.replace(page_input(), feed=FeedView(feed=None, loading=True, error=None)))
    assert loading.view.feed_status == "Loading the versions…"
    failed = versions_page.build(
        dataclasses.replace(page_input(), feed=FeedView(feed=None, loading=False, error="offline"))
    ).view
    assert (failed.feed_status, failed.is_feed_error) == ("Could not load the versions: offline", True)


def test_codex_says_it_never_updates_itself_and_names_its_daemon() -> None:
    npm = AgentInstall(
        agent=AgentKind.CODEX,
        method=InstallMethod.NPM,
        executable="/usr/local/bin/codex",
        version="0.171.0",
        kept_versions=(),
        package_id="@openai/codex",
    )
    installs = AgentInstalls(agent=AgentKind.CODEX, installs=(npm,), on_path=None, daemon_version="0.172.0")

    page = versions_page.build(
        dataclasses.replace(page_input(), agent=AgentKind.CODEX, installs=installs, feed=NO_FEED)
    )

    assert page.view.updates_note == "This install never updates itself. App-server daemon 0.172.0"
    assert page.view.feed_status == ""


def test_codex_freeze_counts_its_folders_and_keeps_every_file_for_the_tip() -> None:
    npm = AgentInstall(
        agent=AgentKind.CODEX,
        method=InstallMethod.NPM,
        executable="/usr/local/bin/codex",
        version="0.171.0",
        kept_versions=(),
        package_id="@openai/codex",
    )
    places = (
        "/home/user/.codex/config.toml",
        "/home/user/.codex/app-server-daemon/settings.json",
        "/data/codex/work/config.toml",
    )

    page = versions_page.build(
        dataclasses.replace(
            page_input(),
            agent=AgentKind.CODEX,
            installs=AgentInstalls(agent=AgentKind.CODEX, installs=(npm,), on_path=None),
            freeze=FreezeState(is_frozen=False, places=places),
        )
    )

    assert page.view.freeze_help == (
        "Turns off the update check in config.toml of every Codex folder (2) and the app-server daemon's own updater."
    )
    assert page.view.freeze_places == "\n".join(places)


def test_nothing_installed_is_an_empty_page() -> None:
    page = versions_page.build(
        dataclasses.replace(
            page_input(),
            installs=installations.no_installs(AgentKind.CLAUDE),
            freeze=FreezeState(is_frozen=False, places=()),
        )
    )

    assert page.lines == ()
    assert page.choices == ()
    assert not page.view.has_installs
    assert not page.view.can_freeze


def test_an_agent_without_installs_offers_its_install_methods_its_own_first() -> None:
    page = versions_page.build(not_installed())

    assert page.install_options == (
        InstallOption(method=InstallMethod.NATIVE, text="native installer (recommended)"),
        InstallOption(method=InstallMethod.NPM, text="npm"),
        InstallOption(method=InstallMethod.HOMEBREW, text="Homebrew"),
    )
    assert page.install_method == InstallMethod.NATIVE
    assert page.view.can_install
    assert page.view.install_help == (
        "Opens a terminal running: /bin/sh -c 'curl -fsSL https://claude.ai/install.sh | bash'"
    )
    assert not page.view.has_installs


def test_a_picked_method_without_its_tool_cannot_install_and_says_why() -> None:
    page = versions_page.build(dataclasses.replace(not_installed(), install_choice=InstallMethod.HOMEBREW))

    assert page.install_method == InstallMethod.HOMEBREW
    assert not page.view.can_install
    assert "brew" in page.view.install_help


def test_an_agent_with_an_install_offers_no_install() -> None:
    page = versions_page.build(
        dataclasses.replace(
            page_input(),
            install_methods=plans.CLAUDE_METHODS_ON_MACOS,
            install_plan=plans.claude_install_on_macos(lambda _: "/usr/bin/tool"),
        )
    )

    assert page.install_options == ()
    assert page.install_method is None
    assert not page.view.can_install
    assert not page.view.has_install_help


def test_the_selected_install_says_what_uninstalling_it_does() -> None:
    def plan(install: AgentInstall) -> SwitchPlan:
        match install.method:
            case InstallMethod.NATIVE:
                return SwitchPlanRemoveFiles(paths=(NATIVE_EXE, "/home/user/.local/share/claude"))
            case InstallMethod.NPM:
                return plans.run("/usr/bin/npm", "uninstall", "--global", "@anthropic-ai/claude-code")
            case _:
                return SwitchPlanUnsupported(reason=SwitchBlock.SYSTEM_PACKAGE)

    system_install = AgentInstall(
        agent=AgentKind.CLAUDE,
        method=InstallMethod.SYSTEM_PACKAGE,
        executable="/usr/bin/claude",
        version="2.1.300",
        kept_versions=(),
    )
    native = versions_page.build(dataclasses.replace(page_input(), uninstall_plan=plan)).view
    npm = versions_page.build(dataclasses.replace(page_input(), uninstall_plan=plan, switch_install=NPM_EXE)).view
    system = versions_page.build(
        dataclasses.replace(
            page_input(),
            uninstall_plan=plan,
            installs=AgentInstalls(agent=AgentKind.CLAUDE, installs=(system_install,), on_path=None),
        )
    ).view

    assert native.can_uninstall
    assert native.uninstall_help == (
        "Uninstalling the selected install removes: /home/user/.local/bin/claude, /home/user/.local/share/claude"
    )
    assert npm.uninstall_help == (
        "Uninstalling the selected install opens a terminal running: "
        "/usr/bin/npm uninstall --global @anthropic-ai/claude-code"
    )
    assert not system.can_uninstall
    assert "package manager" in system.uninstall_help
