"""The agents page's master (the Windows client's SettingsViewModel.Master.cs): the mark, Make master, and the sync with
the master in the form under the table."""

from __future__ import annotations

from agents_toolkit.presentation.settings.sheets.subscription_sheet import SubscriptionSheet
from agents_toolkit.presentation.settings.sheets.sync_sheet import SyncSheet, SyncStep
from agents_toolkit.protocol.models import SeedItem, SyncChange, SyncChangeKind, SyncDirection, SyncReport
from presentation.settings.settings_fakes import MAIN, FakeSettingsActions, open_settings, run, settle, show, tile

RULES = SeedItem(key="claude-rules", relative_path="rules", is_folder=True)
SETTINGS = SeedItem(key="claude-settings", relative_path="settings.json", is_folder=False)
TEAM = tile("team", "Team", has_folder=True)
WORK = tile("work", "Work", has_folder=True)
PREVIEW = SyncReport(
    changes=(
        SyncChange(item_key="claude-rules", path="rules/sql.md", kind=SyncChangeKind.ADDED),
        SyncChange(item_key="claude-settings", path="settings.json", kind=SyncChangeKind.REPLACED),
    ),
    items=(SETTINGS, RULES),
)


def test_the_master_is_marked_and_any_other_subscription_can_become_it() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(master_error="Not found")
        opened = open_settings(actions)
        show(opened, tiles=(MAIN, TEAM, WORK))
        view_model = opened.view_model

        assert [(row.id, row.master_text) for row in view_model.rows] == [
            ("main", view_model.t.master_badge),
            ("team", ""),
            ("work", ""),
        ]
        view_model.select_row("main")
        assert not view_model.can_make_master and not view_model.can_sync
        view_model.select_row("work")
        assert view_model.can_make_master
        view_model.select_row("team")
        assert view_model.can_make_master and view_model.can_sync

        view_model.make_master()
        await settle()
        assert actions.named("set_master") == [(None, "team")]
        assert view_model.subscriptions_error == "Not found" and view_model.has_subscriptions_error

    run(scenario)


def test_take_from_master_lists_the_ticked_items_changes_then_syncs_them_and_says_where_the_backup_went() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(sync_report=PREVIEW)
        opened = open_settings(actions)
        show(opened, tiles=(MAIN, TEAM))
        view_model = opened.view_model
        view_model.select_row("team")

        view_model.take_from_master()
        await settle()
        sync = view_model.sync
        t = view_model.t
        sheet = view_model.sheet
        assert isinstance(sheet, SyncSheet) and not view_model.can_make_master
        assert sheet.card_id == "sync-sheet" and sheet.step == SyncStep.CHOOSE and sheet.can_primary
        assert sync.title == t.format_with(t.sync_title_from, "Main", "Team")
        assert actions.named("sync_preview") == [(None, "team", SyncDirection.FROM_MASTER, None)]
        # Rules are ticked at first, settings not: only the rules' change is listed.
        assert [choice.is_checked for choice in sync.choices] == [False, True]
        assert sync.changes == (f"{t.sync_added} · rules/sql.md",)
        sync.choices[1].toggle()
        assert sync.show_nothing and not sync.can_apply
        sync.choices[0].toggle()
        assert sync.changes == (f"{t.sync_replaced} · settings.json",) and sync.can_apply
        sheet.primary()
        assert sheet.step == SyncStep.REVIEW and sheet.primary_id == "sync-form-apply" and sheet.can_primary
        sheet.back()
        assert sheet.step == SyncStep.CHOOSE
        sheet.primary()

        actions.sync_report = SyncReport(changes=PREVIEW.changes[1:], backup_folder="/data/sync-backups/1")
        sheet.primary()
        await settle()
        assert sheet.step == SyncStep.DONE and sheet.primary_text is None
        assert actions.named("sync") == [(None, "team", SyncDirection.FROM_MASTER, (SETTINGS,))]
        assert sync.done == t.format_with(t.sync_done, 1, "/data/sync-backups/1")
        assert sync.close_text == t.close and not sync.can_apply

        sheet.close()
        assert not view_model.has_sheet and view_model.can_sync

    run(scenario)


def test_give_to_master_names_the_master_as_the_target_and_a_failed_preview_is_told() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(sync_error="That didn't work: no folder")
        opened = open_settings(actions)
        show(opened, tiles=(MAIN, TEAM))
        view_model = opened.view_model
        view_model.select_row("team")

        view_model.give_to_master()
        await settle()
        t = view_model.t
        assert view_model.sync.title == t.format_with(t.sync_title_to, "Team", "Main")
        assert view_model.sync.help == t.format_with(t.sync_help, "Main", "Team")
        assert view_model.sync.error == "That didn't work: no folder" and not view_model.sync.can_apply
        # A subscription's sheet takes the sync's place.
        view_model.open_subscription("main")
        assert isinstance(view_model.sheet, SubscriptionSheet)

    run(scenario)
