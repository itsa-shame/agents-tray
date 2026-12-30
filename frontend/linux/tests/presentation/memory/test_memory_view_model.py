"""Settings › Agents › Memory (the Windows client's MemoryViewModelTests.cs and MemoryImportViewModelTests.cs): the
switch, the store's facts and what keeps it from running in words, and the import of Claude Code's own notes."""

from __future__ import annotations

from agents_toolkit.presentation.memory.import_sheet import ImportStep, MemoryImportSheet
from agents_toolkit.presentation.memory.import_view_model import MemoryImportViewModel
from agents_toolkit.presentation.memory.memory_view_model import MemoryViewModel
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.state_level import StateLevel
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import (
    AgentKind,
    Language,
    MemoryImportChoice,
    MemoryImportGroup,
    MemoryImportResult,
    MemoryInfo,
    MemoryProblem,
    MemoryState,
)
from agents_toolkit.protocol.rpc import BackendError, BackendErrorCode
from presentation.settings.settings_fakes import FakeSettingsActions, run, settle

EN = texts_for(Language.EN)
RU = texts_for(Language.RU)
RUNNING = MemoryInfo(
    version="3.7.5",
    enabled=True,
    state=MemoryState.RUNNING,
    installed=True,
    executable="/home/user/.local/share/AgentsToolkit/memory/3.7.5/ai-memory",
    data_folder="/home/user/.local/share/AgentsToolkit/memory/data",
    url="http://127.0.0.1:49374",
    data_bytes=1_200_000,
)
FEEDBACK = MemoryImportGroup(agent=AgentKind.CLAUDE, project="acme-site", type="feedback", notes=3, new=2)
PROJECT = MemoryImportGroup(agent=AgentKind.CLAUDE, project="acme-site", type="project", notes=5, new=5)


def test_nothing_shows_before_the_facts_are_read_and_off_reads_as_off() -> None:
    page = MemoryViewModel(FakeSettingsActions(), EN)
    assert not page.has_info and not page.can_toggle

    page.show(MemoryInfo(version="3.7.5", executable="/memory/3.7.5/ai-memory"))

    assert page.has_info and page.can_toggle and not page.is_enabled
    assert page.state_text == EN.memory_state_off
    assert page.state_level == StateLevel.NORMAL
    assert page.version_text == EN.format_with(EN.memory_not_downloaded, "3.7.5")
    assert not page.has_address and not page.has_error
    assert not page.is_downloading and not page.can_retry and not page.show_import


def test_a_running_store_shows_its_facts_and_keeps_its_size_when_a_change_brings_none() -> None:
    page = MemoryViewModel(FakeSettingsActions(), EN)

    page.show(RUNNING)

    assert page.is_enabled and page.show_import and page.show_browse
    assert page.state_text == EN.memory_state_running
    assert page.version_text == "3.7.5"
    assert page.program_text == RUNNING.executable
    assert page.data_folder_text == RUNNING.data_folder
    assert page.size_text == "1.2 MB"
    assert page.address_text == "http://127.0.0.1:49374" and page.has_address

    page.show(MemoryInfo(version="3.7.5", enabled=True, state=MemoryState.RUNNING, installed=True))

    assert page.size_text == "1.2 MB"


def test_a_download_shows_how_far_it_is() -> None:
    page = MemoryViewModel(FakeSettingsActions(), EN)

    page.show(
        MemoryInfo(
            version="3.7.5",
            enabled=True,
            state=MemoryState.DOWNLOADING,
            downloaded_bytes=12_000_000,
            download_bytes=30_000_000,
        )
    )

    assert page.is_downloading
    assert page.state_text == EN.format_with(EN.memory_state_downloading_of, "12 MB", "30 MB")
    assert page.state_level == StateLevel.BUSY
    assert page.progress == 0.4

    page.show(MemoryInfo(version="3.7.5", enabled=True, state=MemoryState.DOWNLOADING))

    assert page.state_text == EN.memory_state_downloading
    assert page.progress == 0.0


def test_a_failure_is_worded_with_the_system_s_own_words_and_can_be_tried_again() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions()
        page = MemoryViewModel(actions, EN)

        page.show(
            MemoryInfo(
                version="3.7.5",
                enabled=True,
                state=MemoryState.FAILED,
                problem=MemoryProblem.DOWNLOAD,
                error=" connection reset ",
            )
        )

        assert page.state_text == EN.memory_state_failed
        assert page.state_level == StateLevel.CRITICAL
        assert page.error == f"{EN.memory_problem_download} connection reset"
        assert page.can_retry

        page.retry()
        assert not page.can_toggle and not page.can_retry
        await settle()

        assert actions.named("set_memory_enabled") == [(True,)]
        assert page.error is None and page.is_downloading and page.can_toggle

    run(scenario)


def test_the_switch_saves_at_once_and_a_refusal_is_told_on_the_page() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions()
        page = MemoryViewModel(actions, EN)
        page.refresh()
        await settle()
        assert page.has_info and not page.is_enabled

        page.toggle()
        await settle()

        assert page.is_enabled and page.can_toggle

        actions.memory_answer = lambda _enabled: None
        page.toggle()
        await settle()

        assert actions.named("set_memory_enabled") == [(True,), (False,)]
        assert page.is_enabled
        assert page.error == f"{EN.action_error}: the disk is full"
        assert page.can_toggle

    run(scenario)


def test_a_read_that_fails_is_told_and_the_language_rewords_the_facts() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(memory=None)
        page = MemoryViewModel(actions, EN)

        page.refresh()
        await settle()

        assert not page.has_info
        assert page.error == f"{EN.action_error}: no answer"

        page.show(RUNNING)
        page.show_texts(RU)

        assert page.state_text == RU.memory_state_running
        assert page.error is None

    run(scenario)


def test_clean_all_is_offered_for_an_installed_store_empties_it_and_forgets_what_was_found() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(import_groups=(FEEDBACK,))
        page = MemoryViewModel(actions, EN)
        page.show(MemoryInfo(version="3.7.5"))
        assert not page.show_clean
        page.show(RUNNING)
        assert page.show_clean and page.can_clean
        page.importer.find()
        await settle()
        assert page.importer.has_rows

        page.clean()
        await settle()

        assert actions.named("clean_memory") == [()]
        assert page.cleaned == "The shared memory is empty."
        assert not page.importer.has_rows
        assert page.can_clean

        # A no to the question: nothing is told.
        actions.cleaned = lambda: None
        page.clean()
        await settle()

        assert page.cleaned is None and page.error is None

        def refuse() -> MemoryInfo | None:
            raise BackendError(BackendErrorCode.FAILED, "The store's data was not removed: in use")

        actions.cleaned = refuse
        page.clean()
        await settle()

        assert page.cleaned is None
        assert page.error == f"{EN.action_error}: The store's data was not removed: in use"

    run(scenario)


def test_a_store_that_stops_forgets_what_the_import_found() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(import_groups=(FEEDBACK,))
        page = MemoryViewModel(actions, EN)
        page.show(RUNNING)
        page.importer.find()
        await settle()
        assert page.importer.has_rows

        page.show(MemoryInfo(version="3.7.5", installed=True))

        assert not page.show_import
        assert not page.importer.has_rows and not page.importer.show_none

    run(scenario)


def test_another_agents_notes_about_no_project_read_as_for_all_projects() -> None:
    async def scenario() -> None:
        handbook = MemoryImportGroup(agent=AgentKind.CODEX, project="_global", type="handbook", notes=1, new=1)
        knowledge = MemoryImportGroup(agent=AgentKind.ANTIGRAVITY, project="_global", type="knowledge", notes=2, new=0)
        actions = FakeSettingsActions(import_groups=(FEEDBACK, handbook, knowledge))
        importer = MemoryImportViewModel(actions, EN)
        importer.find()
        await settle()

        assert [row.id for row in importer.rows] == [
            "memory-import:claude:acme-site:feedback",
            "memory-import:codex:_global:handbook",
            "memory-import:antigravity:_global:knowledge",
        ]
        assert importer.rows[1].text == "Codex · all projects · handbook · notes: 1, new: 1"
        assert importer.rows[2].text == "Antigravity · all projects · knowledge · notes: 2, new: 0"

        importer.rows[1].toggle()
        importer.run()
        await settle()

        assert actions.named("import_memory") == [
            ((MemoryImportChoice(agent=AgentKind.CODEX, project="_global", type="handbook"),),)
        ]

    run(scenario)


def test_the_filter_shows_the_rows_that_hold_every_word_and_keeps_hidden_ticks() -> None:
    async def scenario() -> None:
        handbook = MemoryImportGroup(agent=AgentKind.CODEX, project="_global", type="handbook", notes=1, new=1)
        importer = MemoryImportViewModel(FakeSettingsActions(import_groups=(FEEDBACK, PROJECT, handbook)), EN)
        importer.find()
        await settle()
        assert importer.visible_rows == importer.rows
        assert importer.ticked == "Ticked: 0 of 3"

        importer.rows[2].toggle()
        importer.set_filter("  ACME  project ")

        assert [row.id for row in importer.visible_rows] == ["memory-import:claude:acme-site:project"]
        assert not importer.show_no_match
        assert importer.ticked == "Ticked: 1 of 3"
        assert importer.can_import

        importer.set_filter("nothing-like-it")

        assert importer.visible_rows == ()
        assert importer.show_no_match and not importer.can_select_all

        importer.set_filter("")

        assert len(importer.visible_rows) == 3 and importer.rows[2].is_checked

    run(scenario)


def test_select_all_ticks_the_shown_rows_and_then_reads_clear_selection() -> None:
    async def scenario() -> None:
        handbook = MemoryImportGroup(agent=AgentKind.CODEX, project="_global", type="handbook", notes=1, new=1)
        importer = MemoryImportViewModel(FakeSettingsActions(import_groups=(FEEDBACK, PROJECT, handbook)), EN)
        assert not importer.can_select_all
        importer.find()
        await settle()
        assert importer.select_all_text == "Select all"

        importer.set_filter("claude")
        importer.select_all()

        assert [row.is_checked for row in importer.rows] == [True, True, False]
        assert importer.select_all_text == "Clear selection"
        assert importer.ticked == "Ticked: 2 of 3"

        importer.set_filter("")

        # One shown row is not ticked: the button selects again.
        assert importer.select_all_text == "Select all"

        importer.select_all()
        importer.select_all()

        assert not any(row.is_checked for row in importer.rows)
        assert not importer.can_import

    run(scenario)


def test_looking_lists_the_groups_unticked_and_import_waits_for_a_tick() -> None:
    async def scenario() -> None:
        importer = MemoryImportViewModel(FakeSettingsActions(import_groups=(FEEDBACK, PROJECT)), EN)
        assert not importer.has_rows and not importer.show_none

        importer.find()
        await settle()

        assert [row.id for row in importer.rows] == [
            "memory-import:claude:acme-site:feedback",
            "memory-import:claude:acme-site:project",
        ]
        assert importer.rows[0].text == "Claude · acme-site · feedback · notes: 3, new: 2"
        assert not any(row.is_checked for row in importer.rows)
        assert not importer.can_import and not importer.show_none

        importer.rows[1].toggle()

        assert importer.can_import

    run(scenario)


def test_folders_without_notes_say_so() -> None:
    async def scenario() -> None:
        importer = MemoryImportViewModel(FakeSettingsActions(), EN)

        importer.find()
        await settle()

        assert importer.show_none and not importer.has_rows and not importer.has_error

    run(scenario)


def test_import_sends_the_ticked_groups_says_what_was_written_and_reads_again() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(
            import_groups=(FEEDBACK, PROJECT), imported=MemoryImportResult(written=2, unchanged=1)
        )
        importer = MemoryImportViewModel(actions, EN)
        importer.find()
        await settle()
        importer.rows[0].toggle()
        actions.import_groups = (
            MemoryImportGroup(agent=AgentKind.CLAUDE, project="acme-site", type="feedback", notes=3, new=0),
            PROJECT,
        )

        importer.run()
        assert not importer.can_find
        await settle()

        assert actions.named("import_memory") == [
            ((MemoryImportChoice(agent=AgentKind.CLAUDE, project="acme-site", type="feedback"),),)
        ]
        assert importer.done == "Imported: written 2, unchanged 1."
        assert not importer.has_error
        assert importer.rows[0].text == "Claude · acme-site · feedback · notes: 3, new: 0"
        assert not any(row.is_checked for row in importer.rows)
        assert not importer.can_import and importer.can_find

    run(scenario)


def test_notes_the_store_did_not_take_are_named_beside_what_was_written() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(
            import_groups=(FEEDBACK,),
            imported=MemoryImportResult(written=1, unchanged=0, failed=2, error="the page is too large"),
        )
        importer = MemoryImportViewModel(actions, EN)
        importer.find()
        await settle()
        importer.rows[0].toggle()

        importer.run()
        await settle()

        assert importer.done == "Imported: written 1, unchanged 0."
        assert importer.error == "The store did not take 2: the page is too large"

    run(scenario)


def test_an_import_whose_second_read_fails_is_still_told_and_follows_the_language() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(import_groups=(FEEDBACK,), imported=MemoryImportResult(written=3))
        importer = MemoryImportViewModel(actions, EN)
        importer.find()
        await settle()
        importer.rows[0].toggle()
        actions.import_groups = None

        importer.run()
        await settle()

        assert importer.done == "Imported: written 3, unchanged 0."
        assert importer.error == f"{EN.action_error}: the folder cannot be read"
        assert importer.can_find

        importer.show_texts(RU)

        assert importer.done == RU.format_with(RU.memory_import_done, 3, 0)

    run(scenario)


def test_a_refusal_shows_as_an_error_and_keeps_the_rows() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(import_groups=(FEEDBACK,))
        importer = MemoryImportViewModel(actions, EN)
        importer.find()
        await settle()
        importer.rows[0].toggle()
        actions.imported = None

        importer.run()
        await settle()

        assert importer.error == f"{EN.action_error}: the store is off"
        assert not importer.has_done
        assert [row.is_checked for row in importer.rows] == [True]
        assert importer.can_find

    run(scenario)


def test_a_new_language_keeps_the_ticks_and_a_stopped_store_forgets_what_was_found() -> None:
    async def scenario() -> None:
        importer = MemoryImportViewModel(FakeSettingsActions(import_groups=(FEEDBACK, PROJECT)), EN)
        importer.find()
        await settle()
        importer.rows[1].toggle()

        importer.show_texts(RU)

        assert importer.rows[1].text == RU.format_with(RU.memory_import_group, "Claude", "acme-site", "project", 5, 5)
        assert [row.is_checked for row in importer.rows] == [False, True]

        importer.reset()

        assert not importer.has_rows and not importer.show_none and not importer.can_import

    run(scenario)


def test_the_import_sheet_reads_the_folders_as_it_opens_imports_and_back_goes_to_choose() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(import_groups=(FEEDBACK,))
        page = MemoryViewModel(actions, EN)
        opened: list[SheetViewModel] = []
        page.open_sheet = opened.append
        page.open_import()
        assert opened == []

        page.show(RUNNING)
        page.open_import()
        await settle()
        sheet = opened[0]
        assert isinstance(sheet, MemoryImportSheet) and sheet.card_id == "memory-import-sheet"
        assert [step.key for step in sheet.steps] == ["Find", "Choose", "Import"]
        assert sheet.step == ImportStep.CHOOSE and sheet.primary_id == "memory-import-run" and not sheet.can_primary
        assert sheet.close_text == EN.cancel

        page.importer.rows[0].toggle()
        sheet.primary()
        await settle()
        assert sheet.step == ImportStep.IMPORT and sheet.can_go_back and sheet.primary_text is None
        assert sheet.close_text == EN.close
        sheet.back()
        assert sheet.step == ImportStep.CHOOSE

        closed: list[bool] = []
        sheet.closed.connect(lambda: closed.append(True))
        page.show(MemoryInfo(version="3.7.5", installed=True))
        assert closed == [True] and sheet.is_closed

    run(scenario)


def test_nothing_found_ends_the_import_sheet_on_find_with_close() -> None:
    async def scenario() -> None:
        page = MemoryViewModel(FakeSettingsActions(import_groups=()), EN)
        opened: list[SheetViewModel] = []
        page.open_sheet = opened.append
        page.show(RUNNING)
        page.open_import()
        await settle()
        sheet = opened[0]
        assert isinstance(sheet, MemoryImportSheet)
        assert sheet.step == ImportStep.FIND and sheet.primary_text is None and sheet.close_text == EN.close

    run(scenario)
