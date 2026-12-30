"""The toolkit's history on the Toolkit page and in its sheets (docs/toolkit-history/PLAN.md; the Windows client's
ToolkitHistoryTests.cs)."""

from __future__ import annotations

import asyncio
from datetime import UTC, datetime

import pytest

from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.text_toolkit_history import toolkit_agent
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.presentation.toolkit.clear_sheet import ToolkitClearSheet
from agents_toolkit.presentation.toolkit.history_sheet import PAGE_SIZE, ToolkitHistorySheet
from agents_toolkit.presentation.toolkit.view_model import HISTORY_SHOWN, ToolkitViewModel
from agents_toolkit.protocol.models import (
    Language,
    ToolkitChangeInfo,
    ToolkitDiffHunk,
    ToolkitDiffLine,
    ToolkitDiffLineKind,
    ToolkitEntryChangeInfo,
    ToolkitHistoryCause,
    ToolkitHistoryChange,
    ToolkitHistoryEntryInfo,
    ToolkitHistoryFolder,
    ToolkitHistoryPageInfo,
    ToolkitHistoryRecordInfo,
    ToolkitInfo,
    ToolkitKind,
    ToolkitTextDiff,
    ToolkitTextKind,
)
from presentation.settings.settings_fakes import FakeSettingsActions, run, settle

EN = texts_for(Language.EN)
NEWEST = "20261218-101500-000-000"
OLDER = "20261217-090000-000-000"
EDIT = ToolkitHistoryRecordInfo(
    id=NEWEST,
    time=datetime(2026, 12, 18, 10, 15, tzinfo=UTC),
    cause=ToolkitHistoryCause.PASS,
    entries=(
        ToolkitHistoryEntryInfo(
            kind=ToolkitKind.SKILLS, name="review", change=ToolkitHistoryChange.CHANGED, origins=("local/main",)
        ),
        ToolkitHistoryEntryInfo(
            kind=ToolkitKind.RULES, name="style", change=ToolkitHistoryChange.ADDED, origins=("local/gone",)
        ),
    ),
    folders=(ToolkitHistoryFolder(id="local/gone", subscription="Old work"),),
)
MERGE = ToolkitHistoryRecordInfo(
    id=OLDER,
    time=datetime(2026, 12, 17, 9, 0, tzinfo=UTC),
    cause=ToolkitHistoryCause.MERGE,
    entries=(ToolkitHistoryEntryInfo(kind=ToolkitKind.SKILLS, name="review", change=ToolkitHistoryChange.ADDED),),
)
EDIT_CHANGE = ToolkitChangeInfo(
    record=EDIT,
    entries=(
        ToolkitEntryChangeInfo(
            kind=ToolkitKind.SKILLS,
            name="review",
            change=ToolkitHistoryChange.CHANGED,
            texts=(
                ToolkitTextDiff(
                    kind=ToolkitTextKind.FILE,
                    name="SKILL.md",
                    change=ToolkitHistoryChange.CHANGED,
                    hunks=(
                        ToolkitDiffHunk(
                            lines=(
                                ToolkitDiffLine(kind=ToolkitDiffLineKind.CONTEXT, text="Read the diff."),
                                ToolkitDiffLine(kind=ToolkitDiffLineKind.REMOVED, text="Once."),
                                ToolkitDiffLine(kind=ToolkitDiffLineKind.ADDED, text="Twice."),
                            )
                        ),
                        ToolkitDiffHunk(
                            old_start=20,
                            new_start=20,
                            lines=(ToolkitDiffLine(kind=ToolkitDiffLineKind.ADDED, text="The end."),),
                        ),
                    ),
                ),
                ToolkitTextDiff(
                    kind=ToolkitTextKind.FILE,
                    name="tool.bin",
                    change=ToolkitHistoryChange.ADDED,
                    binary=True,
                    new_size=5,
                ),
            ),
            can_restore=True,
            in_undo=True,
        ),
        ToolkitEntryChangeInfo(
            kind=ToolkitKind.RULES, name="style", change=ToolkitHistoryChange.ADDED, can_restore=True
        ),
    ),
    can_undo=True,
)


def _name(folder: str) -> str:
    return "[local/main]" if folder == "local/main" else folder


def _page(actions: FakeSettingsActions, sheets: list[SheetViewModel]) -> ToolkitViewModel:
    page = ToolkitViewModel(actions, EN)
    page.folder_name = _name
    page.open_sheet = sheets.append
    return page


def _sheet(actions: FakeSettingsActions) -> ToolkitHistorySheet:
    actions.pages.append(ToolkitHistoryPageInfo(records=(EDIT, MERGE)))
    actions.changes[NEWEST] = EDIT_CHANGE
    actions.changes[OLDER] = ToolkitChangeInfo(record=MERGE)
    return ToolkitHistorySheet(actions, EN, _name)


def _asked(actions: FakeSettingsActions) -> list[tuple[object, ...]]:
    return [args for name, args in actions.calls if name == "toolkit_history"]


def test_the_page_reads_the_newest_changes_once_per_newest_change() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions()
        actions.pages.append(ToolkitHistoryPageInfo(records=(EDIT, MERGE)))
        page = _page(actions, [])

        page.show(ToolkitInfo(enabled=True, last_change=NEWEST))
        await settle()
        page.show(ToolkitInfo(enabled=True, busy=True, last_change=NEWEST))
        page.show(ToolkitInfo(enabled=True, last_change="20261218-110000-000-000"))
        await settle()

        assert _asked(actions) == [(None, HISTORY_SHOWN, None), (None, HISTORY_SHOWN, None)]
        assert page.shows_history_empty
        assert not page.has_history

    run(scenario)


def test_a_page_row_words_its_change_and_opens_it_in_the_sheet() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions()
        actions.pages.append(ToolkitHistoryPageInfo(records=(EDIT, MERGE)))
        sheets: list[SheetViewModel] = []
        page = _page(actions, sheets)
        page.show(ToolkitInfo(enabled=True, last_change=NEWEST))
        await settle()
        row = page.history_rows[0]
        actions.pages.append(ToolkitHistoryPageInfo(records=(EDIT, MERGE)))
        actions.changes[OLDER] = ToolkitChangeInfo(record=MERGE)

        page.open_history(page.history_rows[1].record_id)
        await settle()

        from_ = EN.format_with(EN.toolkit_history_from, "[local/main], Old work")
        assert row.title == f"{EN.toolkit_cause_pass} · {from_}"
        assert row.entries == f"skill review — {EN.toolkit_history_changed} · rule style — {EN.toolkit_history_added}"
        assert row.id == f"toolkit-history-row:{NEWEST}"
        sheet = sheets[0]
        assert isinstance(sheet, ToolkitHistorySheet)
        assert sheet.records[1].is_selected
        assert sheet.records[1].id == f"toolkit-change:{OLDER}"
        assert sheet.entries == ()

    run(scenario)


def test_the_sheet_opens_the_newest_change_with_its_first_entrys_diff_and_what_an_undo_does() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions()
        sheet = _sheet(actions)

        sheet.start()
        await settle()

        assert _asked(actions) == [(None, PAGE_SIZE, None)]
        assert sheet.records[0].is_selected
        assert [entry.key for entry in sheet.entries] == ["skills/review", "rules/style"]
        assert [line.text for line in sheet.lines] == [
            f"SKILL.md — {EN.toolkit_history_changed}",
            "  Read the diff.",
            "− Once.",
            "+ Twice.",
            "⋯",
            "+ The end.",
            f"tool.bin — {EN.toolkit_history_added}",
            EN.format_with(EN.toolkit_diff_binary, "—", "5"),
        ]
        assert sheet.lines[3].is_added and sheet.lines[2].is_removed and sheet.lines[0].is_header
        assert sheet.lines[3].id == "toolkit-diff-line:3"
        takes = EN.format_with(EN.toolkit_history_undo_takes, "skill review")
        assert sheet.undo_text == f"{takes}\n{EN.format_with(EN.toolkit_history_undo_leaves, 'rule style')}"
        assert sheet.can_primary
        assert sheet.primary_text == EN.toolkit_history_undo
        assert sheet.primary_id == "toolkit-undo"
        assert sheet.can_restore
        assert not sheet.has_more

    run(scenario)


def test_a_change_chosen_while_the_newest_one_loads_stays_open() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions()
        sheet = _sheet(actions)
        newest: asyncio.Future[ToolkitChangeInfo] = asyncio.get_running_loop().create_future()
        actions.held_changes[NEWEST] = newest
        sheet.start()
        await settle()

        sheet.choose(OLDER)
        await settle()
        newest.set_result(EDIT_CHANGE)
        await settle()

        assert sheet.records[1].is_selected
        assert not sheet.records[0].is_selected
        assert sheet.entries == ()

    run(scenario)


def test_restore_puts_the_chosen_entry_back_and_the_same_change_stays_open() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions()
        sheet = _sheet(actions)
        sheet.start()
        await settle()
        sheet.choose_entry("rules/style")
        actions.pages.append(ToolkitHistoryPageInfo(records=(EDIT, MERGE)))

        sheet.restore()
        await settle()

        assert ("restore_toolkit", (NEWEST, "rules/style")) in actions.calls
        assert sheet.note == EN.toolkit_history_restored
        assert len(_asked(actions)) == 2
        assert sheet.records[0].is_selected
        assert sheet.lines == ()

    run(scenario)


def test_undo_says_what_it_left_as_it_is() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(undo_left=("rules/style",))
        sheet = _sheet(actions)
        sheet.start()
        await settle()

        sheet.primary()
        await settle()

        assert ("undo_toolkit", (NEWEST,)) in actions.calls
        assert sheet.note == EN.format_with(EN.toolkit_history_undone_left, "rule style")

    run(scenario)


def test_only_this_entry_narrows_the_list_and_all_entries_widens_it_again() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions()
        sheet = _sheet(actions)
        sheet.start()
        await settle()
        actions.pages.extend([ToolkitHistoryPageInfo(records=(EDIT, MERGE)), ToolkitHistoryPageInfo(records=(EDIT,))])

        sheet.narrow("skills/review")
        await settle()
        narrowed = (sheet.has_filter, sheet.filter_text, sheet.can_narrow)
        sheet.narrow(None)
        await settle()

        assert _asked(actions)[1] == (None, PAGE_SIZE, "skills/review")
        assert narrowed == (True, EN.format_with(EN.toolkit_history_filter, "skill review"), False)
        assert _asked(actions)[2] == (None, PAGE_SIZE, None)
        assert not sheet.has_filter

    run(scenario)


def test_older_changes_come_after_the_shown_ones_and_a_refusal_shows_under_the_sheet() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions()
        actions.pages.append(ToolkitHistoryPageInfo(records=(EDIT,), next=NEWEST))
        actions.changes[NEWEST] = EDIT_CHANGE
        sheet = ToolkitHistorySheet(actions, EN, _name)
        sheet.start()
        await settle()
        actions.pages.extend([ToolkitHistoryPageInfo(records=(MERGE,)), None])

        sheet.more()
        await settle()
        after_more = [row.record_id for row in sheet.records]
        sheet.more()
        await settle()
        asked_at_the_end = len(_asked(actions))
        sheet.start()
        await settle()

        assert after_more == [NEWEST, OLDER]
        assert _asked(actions)[1] == (NEWEST, PAGE_SIZE, None)
        assert not sheet.has_more
        assert asked_at_the_end == 2
        assert sheet.error is not None

    run(scenario)


def test_clear_history_asks_in_a_sheet_then_the_page_reads_the_new_start() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions()
        sheets: list[SheetViewModel] = []
        page = _page(actions, sheets)
        page.show(ToolkitInfo(enabled=True))
        await settle()

        page.open_clear()
        clear = sheets[0]
        assert isinstance(clear, ToolkitClearSheet)
        clear.primary()
        await settle()

        assert ("clear_toolkit_history", ()) in actions.calls
        assert clear.is_closed
        assert clear.primary_id == "toolkit-clear-history"
        assert len(_asked(actions)) == 2

    run(scenario)


@pytest.mark.parametrize(
    ("kind", "format_name", "agent"),
    [
        (ToolkitTextKind.NATIVE, "claude-rule", "Claude"),
        (ToolkitTextKind.HIDDEN_NATIVE, "codex-server", "Codex"),
        (ToolkitTextKind.NATIVE, "agy-agent", "Antigravity"),
    ],
)
def test_an_agents_own_text_is_named_after_its_agent(kind: ToolkitTextKind, format_name: str, agent: str) -> None:
    part = EN.toolkit_part(ToolkitTextDiff(kind=kind, name=format_name, change=ToolkitHistoryChange.CHANGED))

    assert agent in part
    assert toolkit_agent(format_name) == agent
