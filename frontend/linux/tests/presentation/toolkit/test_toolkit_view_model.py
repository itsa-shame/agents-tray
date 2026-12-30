"""Settings › Agents › Shared toolkit and its sheet (the Windows client's ToolkitViewModelTests.cs and
ToolkitMergeSheetViewModelTests.cs): the switch, the facts, every subscription's box, the first merge, a join and
resolving."""

from __future__ import annotations

from datetime import UTC, datetime

from agents_toolkit.presentation.card.models import AccountRow
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.presentation.toolkit.merge_sheet import ToolkitMergeSheet
from agents_toolkit.presentation.toolkit.view_model import ToolkitViewModel
from agents_toolkit.protocol.models import (
    Language,
    NotHereReason,
    ToolkitChange,
    ToolkitChangeKind,
    ToolkitConflictInfo,
    ToolkitCount,
    ToolkitFolderChanges,
    ToolkitFolderInfo,
    ToolkitInfo,
    ToolkitKind,
    ToolkitNote,
    ToolkitNoteKind,
    ToolkitPreviewInfo,
    ToolkitVariantInfo,
    ToolkitVariantKind,
)
from presentation.settings.settings_fakes import FakeSettingsActions, run, settle

EN = texts_for(Language.EN)
BUILD = "build-box"
ON = ToolkitInfo(
    enabled=True,
    counts=(ToolkitCount(kind=ToolkitKind.SKILLS, count=4), ToolkitCount(kind=ToolkitKind.SERVERS, count=2)),
    folders=(
        ToolkitFolderInfo(folder="local/main", account_id="main"),
        ToolkitFolderInfo(folder="local/work", account_id="work", failed=2),
        ToolkitFolderInfo(folder=f"{BUILD}/main", machine_id=BUILD, account_id="main", unread="not connected"),
    ),
    last_pass=datetime(2026, 12, 17, 10, 0, tzinfo=UTC),
)
REVIEW = ToolkitConflictInfo(
    id="skills/review",
    variants=(
        ToolkitVariantInfo(id="a", folders=("local/main",), text="Review the diff."),
        ToolkitVariantInfo(id="b", folders=("local/work", f"{BUILD}/main"), text="Review every file."),
        ToolkitVariantInfo(id="gone", folders=("local/spare",), kind=ToolkitVariantKind.REMOVED),
    ),
    kind=ToolkitKind.SKILLS,
    name="review",
)
LOST = ToolkitConflictInfo(
    id="removed:local/work",
    variants=(
        ToolkitVariantInfo(id="remove", folders=("local/work",), kind=ToolkitVariantKind.REMOVED),
        ToolkitVariantInfo(id="restore", kind=ToolkitVariantKind.RESTORE),
    ),
    removed_in="local/work",
    keys=("skills/a", "skills/b", "rules/c"),
)
CHANGES = ToolkitPreviewInfo(
    changes=(
        ToolkitFolderChanges(
            folder="local/work",
            changes=(
                ToolkitChange(kind=ToolkitKind.SKILLS, name="review", change=ToolkitChangeKind.REPLACED),
                ToolkitChange(
                    kind=ToolkitKind.SERVERS,
                    name="files",
                    change=ToolkitChangeKind.ADDED,
                    not_here=NotHereReason.OTHER_OS,
                ),
                ToolkitChange(
                    kind=ToolkitKind.AGENTS,
                    name="planner",
                    change=ToolkitChangeKind.ADDED,
                    notes=(ToolkitNote(kind=ToolkitNoteKind.SHELL_INJECTION),),
                ),
            ),
        ),
    )
)


def _account(id: str, machine: str | None = None, connected: bool = True) -> AccountRow:
    return AccountRow(
        id=id,
        name=id,
        plan="",
        is_default=False,
        can_remove=True,
        limits=(),
        no_data_text=None,
        updated_text="",
        machine_id=machine,
        shared_toolkit=connected,
    )


def _page(actions: FakeSettingsActions, sheets: list[SheetViewModel]) -> ToolkitViewModel:
    page = ToolkitViewModel(actions, EN)
    page.folder_name = lambda folder: f"[{folder}]"
    page.open_sheet = sheets.append
    return page


def test_off_shows_the_switch_alone_and_on_shows_what_the_toolkit_holds() -> None:
    page = _page(FakeSettingsActions(), [])
    assert not page.has_info
    assert not page.can_toggle

    page.show(ToolkitInfo())
    assert page.can_toggle
    assert not page.is_enabled
    assert page.last_pass_text == EN.toolkit_never

    page.show(ON)
    assert page.is_enabled
    assert page.counts_text == EN.format_with(EN.toolkit_counts, 4, 0, 0, 2)
    assert ON.last_pass is not None and page.last_pass_text == EN.toolkit_when(ON.last_pass)
    assert not page.has_conflicts


def test_every_subscription_has_its_box_with_what_the_last_pass_found_of_its_folder() -> None:
    page = _page(FakeSettingsActions(), [])
    page.show(ON)
    page.show_subscriptions(
        (_account("main"), _account("work"), _account("main", BUILD), _account("spare", connected=False))
    )

    rows = page.subscriptions
    assert [row.id for row in rows] == [
        "toolkit-subscription:local/main",
        "toolkit-subscription:local/work",
        f"toolkit-subscription:{BUILD}/main",
        "toolkit-subscription:local/spare",
    ]
    assert [row.text for row in rows] == ["[local/main]", "[local/work]", f"[{BUILD}/main]", "[local/spare]"]
    assert [row.is_checked for row in rows] == [True, True, True, False]
    assert rows[1].note == EN.format_with(EN.toolkit_failed, 2)
    assert rows[2].note == EN.format_with(EN.toolkit_unread, "not connected")

    # A server that follows another computer's toolkit says so on each of its subscriptions.
    page.show(ToolkitInfo(enabled=True, folders=ON.folders, foreign=(BUILD,)))
    assert page.subscriptions[2].note == EN.toolkit_foreign
    assert page.subscriptions[0].note is None


def test_turning_it_on_opens_the_first_merge_and_turning_it_off_saves_at_once() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(previews=[ToolkitPreviewInfo()])
        sheets: list[SheetViewModel] = []
        page = _page(actions, sheets)
        page.show(ToolkitInfo())

        page.toggle()
        await settle()
        assert isinstance(sheets[0], ToolkitMergeSheet)
        assert sheets[0].title == EN.toolkit_enable_title
        assert ("toolkit_preview", (None, None, None)) in actions.calls

        page.show(ON)
        page.toggle()
        await settle()
        assert ("disable_toolkit", ()) in actions.calls
        assert not page.is_enabled
        assert len(sheets) == 1

    run(scenario)


def test_a_box_ticked_while_on_opens_that_subscription_s_merge_and_other_boxes_save_at_once() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(previews=[ToolkitPreviewInfo()], toolkit_error="the subscription is gone")
        sheets: list[SheetViewModel] = []
        page = _page(actions, sheets)
        page.show(ON)
        page.show_subscriptions((_account("main", BUILD, connected=False), _account("work")))

        page.toggle_subscription(page.subscriptions[0])
        await settle()
        assert sheets[0].title == EN.format_with(EN.toolkit_join_title, f"[{BUILD}/main]")
        assert ("toolkit_preview", (BUILD, "main", None)) in actions.calls

        page.toggle_subscription(page.subscriptions[1])
        await settle()
        assert ("set_shared_toolkit", (None, "work", False, None)) in actions.calls
        assert page.error == "the subscription is gone"

    run(scenario)


def test_the_first_merge_waits_for_a_choice_shows_the_changes_then_turns_it_on() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(previews=[ToolkitPreviewInfo(conflicts=(REVIEW,)), CHANGES])
        sheets: list[SheetViewModel] = []
        page = _page(actions, sheets)
        page.show(ToolkitInfo())
        page.toggle()
        await settle()
        sheet = sheets[0]
        assert isinstance(sheet, ToolkitMergeSheet)

        assert [step.key for step in sheet.steps] == ["Conflicts", "Changes"]
        assert sheet.conflicts[0].title == f"{EN.toolkit_kind_skill} review"
        assert [variant.label for variant in sheet.conflicts[0].variants] == [
            EN.format_with(EN.toolkit_variant_from, "[local/main]"),
            EN.format_with(EN.toolkit_variant_from, f"[local/work], [{BUILD}/main]"),
            EN.toolkit_variant_removed,
        ]
        assert not sheet.can_primary
        sheet.choose("skills/review", "b")
        assert sheet.conflicts[0].chosen_text == "Review every file."
        assert sheet.can_primary

        sheet.primary()
        await settle()
        assert ("toolkit_preview", (None, None, {"skills/review": "b"})) in actions.calls
        assert sheet.is_changes_step
        assert sheet.primary_text == EN.toolkit_enable_button
        assert sheet.changes_text.split("\n") == [
            "[local/work]",
            f"    {EN.toolkit_change_replaced} · {EN.toolkit_kind_skill} review",
            f"    {EN.toolkit_change_added} · {EN.toolkit_kind_server} files — {EN.toolkit_not_here_other_os}",
            f"    {EN.toolkit_change_added} · {EN.toolkit_kind_agent} planner",
            "        " + EN.toolkit_note_shell_injection,
        ]

        sheet.primary()
        await settle()
        assert ("enable_toolkit", ({"skills/review": "b"},)) in actions.calls
        assert sheet.is_closed
        assert page.is_enabled

    run(scenario)


def test_folders_that_changed_meanwhile_bring_the_sheet_back_to_the_open_conflicts() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(previews=[ToolkitPreviewInfo(), ToolkitPreviewInfo(conflicts=(LOST,))])
        sheets: list[SheetViewModel] = []
        page = _page(actions, sheets)
        page.show(ToolkitInfo())
        page.toggle()
        await settle()
        sheet = sheets[0]
        assert isinstance(sheet, ToolkitMergeSheet)
        assert sheet.show_no_conflicts
        assert sheet.can_primary

        sheet.primary()
        await settle()
        assert sheet.is_conflicts_step
        assert sheet.error == EN.toolkit_conflicts_changed
        assert sheet.conflicts[0].title == EN.format_with(EN.toolkit_mass_removal, "[local/work]", 3)
        assert [variant.label for variant in sheet.conflicts[0].variants] == [
            EN.toolkit_variant_remove_all,
            EN.format_with(EN.toolkit_variant_restore, "[local/work]"),
        ]

    run(scenario)


def test_resolving_takes_the_open_conflicts_has_no_steps_and_applies_the_choices() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions()
        sheets: list[SheetViewModel] = []
        page = _page(actions, sheets)
        page.show(ToolkitInfo(enabled=True, conflicts=(REVIEW, LOST)))
        assert page.has_conflicts
        assert page.conflicts_text.split("\n")[0] == f"{EN.toolkit_kind_skill} review"

        page.open_resolve()
        sheet = sheets[0]
        assert isinstance(sheet, ToolkitMergeSheet)
        assert sheet.steps == ()
        assert sheet.title == EN.toolkit_resolve_title
        assert sheet.primary_text == EN.toolkit_apply_button
        sheet.choose("skills/review", "gone")
        assert not sheet.can_primary
        sheet.choose("removed:local/work", "remove")
        sheet.primary()
        await settle()

        assert ("resolve_toolkit", ({"skills/review": "gone", "removed:local/work": "remove"},)) in actions.calls
        assert not any(call[0] == "toolkit_preview" for call in actions.calls)
        assert sheet.is_closed
        assert not page.has_conflicts

    run(scenario)


def test_the_page_s_read_shows_the_toolkit_as_the_backend_has_it() -> None:
    async def scenario() -> None:
        page = _page(FakeSettingsActions(), [])
        page.refresh()
        await settle()
        assert page.has_info

    run(scenario)
