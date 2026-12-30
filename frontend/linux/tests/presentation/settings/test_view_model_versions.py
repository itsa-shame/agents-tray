"""The versions page as the view model runs it: scans, feeds, plans, drafts (SettingsViewModel.Versions.cs)."""

from __future__ import annotations

from datetime import UTC, datetime

from agents_toolkit.presentation.settings.page_ids import SettingsPageId
from agents_toolkit.presentation.settings.sheets.versions_sheet import VersionsSheet
from agents_toolkit.protocol.models import (
    AgentFeed,
    AgentInstall,
    AgentInstalls,
    AgentKind,
    AgentVersionPref,
    FreezeState,
    InstallMethod,
    SettingsDraft,
    VersionChoices,
    VersionList,
    VersionsSnapshot,
)
from presentation.settings import plans
from presentation.settings.settings_fakes import (
    FakeSettingsActions,
    Opened,
    open_settings,
    run,
    saved_config,
    settle,
    show,
)

NATIVE_EXE = "/home/user/.local/bin/claude"
NPM_EXE = "/usr/local/bin/claude"
NATIVE = AgentInstall(
    agent=AgentKind.CLAUDE, method=InstallMethod.NATIVE, executable=NATIVE_EXE, version="2.1.332", kept_versions=()
)
NPM = AgentInstall(
    agent=AgentKind.CLAUDE,
    method=InstallMethod.NPM,
    executable=NPM_EXE,
    version="2.1.300",
    kept_versions=(),
    package_id="@anthropic-ai/claude-code",
)
SNAPSHOT = VersionsSnapshot(
    installs=(AgentInstalls(agent=AgentKind.CLAUDE, installs=(NATIVE, NPM), on_path=NPM_EXE),),
    freezes={AgentKind.CLAUDE: FreezeState(is_frozen=False, places=("/home/user/.claude/settings.json",))},
)
FEED = AgentFeed(
    agent=AgentKind.CLAUDE,
    list=VersionList(versions=("2.1.332", "2.1.330"), latest="2.1.332", stable="2.1.330"),
    fetched_at=datetime.now(UTC),
)


def actions() -> FakeSettingsActions:
    return FakeSettingsActions(
        snapshot=SNAPSHOT,
        feeds={AgentKind.CLAUDE: FEED},
        switch_plan=plans.switch_on_linux(lambda _: "/usr/bin/npm"),
        methods={AgentKind.CODEX: (InstallMethod.STANDALONE, InstallMethod.NPM)},
        install_plan=plans.run("/bin/sh", "-c", "curl -fsSL https://chatgpt.com/codex/install.sh | sh"),
    )


async def versions_page(fake: FakeSettingsActions | None = None) -> Opened:
    opened = open_settings(fake if fake is not None else actions())
    show(opened)
    opened.view_model.select_page(SettingsPageId.VERSIONS)
    await settle()
    return opened


def test_showing_the_page_scans_the_installs_and_loads_the_versions() -> None:
    async def scenario() -> None:
        opened = await versions_page()
        view_model = opened.view_model

        assert opened.actions.scans == 1
        assert [(row.executable, row.is_tray, row.is_on_path) for row in view_model.install_rows] == [
            (NATIVE_EXE, True, False),
            (NPM_EXE, False, True),
        ]
        assert view_model.install_rows[1].on_path_text == "PATH"
        assert [option.text for option in view_model.version_agent_options] == [
            "Claude",
            "Codex (not installed)",
            "Antigravity (not installed)",
        ]
        assert view_model.selected_version_agent == AgentKind.CLAUDE
        assert view_model.selected_target_version == "2.1.332"
        assert [option.value for option in view_model.target_version_options] == ["2.1.332", "2.1.330"]
        assert view_model.versions_view.feed_status.startswith("latest 2.1.332 · stable 2.1.330")
        assert view_model.versions_view.can_freeze and not view_model.has_no_install_rows

    run(scenario)


def test_a_refresh_soon_after_does_not_scan_again_but_rescan_does() -> None:
    async def scenario() -> None:
        opened = await versions_page()

        show(opened)
        await settle()
        assert opened.actions.scans == 1

        opened.view_model.rescan()
        await settle()
        assert opened.actions.scans == 2
        assert opened.actions.named("version_feed")[-1] == (None, AgentKind.CLAUDE, True)

    run(scenario)


def test_switching_a_selected_install_to_another_version_opens_its_terminal() -> None:
    async def scenario() -> None:
        opened = await versions_page()
        view_model = opened.view_model

        view_model.choose_target_version("2.1.330")
        await settle()
        assert view_model.versions_view.can_switch
        assert view_model.versions_view.switch_help == f"Opens a terminal running: {NATIVE_EXE} install 2.1.330"
        assert view_model.can_open_install_actions and not view_model.can_open_install
        view_model.open_switch()
        sheet = view_model.sheet
        assert isinstance(sheet, VersionsSheet) and sheet.card_id == "switch-sheet"
        assert sheet.primary_id == "versions-switch-run" and sheet.subject == NATIVE_EXE and sheet.can_primary
        sheet.primary()
        sheet.primary()
        assert not sheet.is_choice_step and sheet.busy_text == view_model.t.versions_wait_switch
        sheet.close()

        view_model.select_install(NPM_EXE)
        await settle()
        assert [row.is_selected for row in view_model.install_rows] == [False, True]
        assert view_model.selected_target_version == "2.1.300"
        assert opened.actions.named("switch_version") == [(NATIVE, "2.1.330")]

    run(scenario)


def test_the_tray_s_install_is_drafted_and_a_scan_follows_apply() -> None:
    async def scenario() -> None:
        opened = await versions_page()
        view_model = opened.view_model

        view_model.choose_install(NPM_EXE)
        assert [row.is_tray for row in view_model.install_rows] == [False, True]
        assert view_model.can_apply
        view_model.choose_install(NATIVE_EXE)
        assert not view_model.can_apply

        view_model.choose_install(NPM_EXE)
        view_model.apply_draft()
        await settle()
        assert opened.actions.applied == [
            SettingsDraft(versions=VersionChoices(installs={AgentKind.CLAUDE: NPM_EXE}, freezes={}))
        ]
        assert opened.actions.scans == 2

    run(scenario)


def test_a_drafted_freeze_shows_as_applied_while_it_is_written() -> None:
    async def scenario() -> None:
        opened = await versions_page()
        view_model = opened.view_model

        view_model.toggle_freeze()
        assert view_model.versions_view.freeze_checked and view_model.can_apply
        view_model.apply_draft()
        assert view_model.versions_view.freeze_checked
        await settle()

        choices = VersionChoices(installs={}, freezes={AgentKind.CLAUDE: True})
        assert opened.actions.named("apply_freezes") == [(choices,)]
        assert opened.actions.scans == 2
        # The fake's scan still says "not frozen": the agents' files are what counts once written.
        assert not view_model.versions_view.freeze_checked

    run(scenario)


def test_an_agent_without_installs_offers_its_install_methods() -> None:
    async def scenario() -> None:
        opened = await versions_page()
        view_model = opened.view_model

        view_model.choose_version_agent(AgentKind.CODEX)
        await settle()

        assert view_model.has_no_install_rows
        assert [option.value for option in view_model.install_method_options] == [
            InstallMethod.STANDALONE,
            InstallMethod.NPM,
        ]
        assert view_model.selected_install_method == InstallMethod.STANDALONE
        assert view_model.versions_view.can_install and view_model.can_open_install
        view_model.open_install()
        sheet = view_model.sheet
        assert isinstance(sheet, VersionsSheet) and sheet.steps[0].key == "Method"
        view_model.choose_install_method(InstallMethod.NPM)
        await settle()
        sheet.primary()
        assert opened.actions.named("install_agent") == [(None, AgentKind.CODEX, InstallMethod.NPM)]
        assert sheet.close_text == view_model.t.close and sheet.done_text is None

    run(scenario)


def test_the_selected_install_is_uninstalled_from_its_sheet_which_is_the_question() -> None:
    async def scenario() -> None:
        fake = actions()
        fake.uninstall_plan = plans.run("/usr/bin/npm", "uninstall", "--global", "@anthropic-ai/claude-code")
        opened = await versions_page(fake)
        view_model = opened.view_model

        view_model.open_uninstall()
        sheet = view_model.sheet
        assert isinstance(sheet, VersionsSheet) and sheet.card_id == "uninstall-sheet"
        assert sheet.primary_text == view_model.t.uninstall_confirm and sheet.primary_id == "versions-uninstall-run"
        await settle()
        assert view_model.versions_view.can_uninstall and sheet.can_primary
        sheet.primary()
        await settle()

        assert opened.actions.named("uninstall") == [(NATIVE,)]
        assert not sheet.is_choice_step

    run(scenario)


def test_a_feed_that_fails_says_so() -> None:
    async def scenario() -> None:
        fake = actions()
        fake.feed_error = "offline"
        opened = await versions_page(fake)

        assert opened.view_model.versions_view.is_feed_error
        assert opened.view_model.versions_view.feed_status == "Could not load the versions: offline"

    run(scenario)


def test_a_frozen_agent_that_moved_on_goes_back_or_keeps_the_new_version() -> None:
    async def scenario() -> None:
        fake = actions()
        fake.snapshot = VersionsSnapshot(
            installs=SNAPSHOT.installs,
            freezes={AgentKind.CLAUDE: FreezeState(is_frozen=True, places=("/home/user/.claude/settings.json",))},
        )
        opened = open_settings(fake)
        frozen_at = {AgentKind.CLAUDE: AgentVersionPref(install=None, pinned="2.1.330")}
        show(opened, saved_config(versions=frozen_at))
        opened.view_model.select_page(SettingsPageId.VERSIONS)
        await settle()
        view_model = opened.view_model

        assert view_model.versions_view.has_drift
        assert view_model.versions_view.can_switch_back
        view_model.switch_back()
        view_model.keep_version()

        assert fake.named("switch_version") == [(NATIVE, "2.1.330")]
        assert fake.named("pin_version") == [(None, AgentKind.CLAUDE, "2.1.332")]

    run(scenario)


def test_a_change_applied_during_a_scan_is_read_by_one_more_scan() -> None:
    async def scenario() -> None:
        opened = open_settings(actions())
        show(opened)
        view_model = opened.view_model
        view_model.select_page(SettingsPageId.VERSIONS)
        await settle()
        view_model.choose_install(NPM_EXE)

        view_model.rescan()
        view_model.apply_draft()
        await settle()

        assert opened.actions.scans == 3

    run(scenario)
