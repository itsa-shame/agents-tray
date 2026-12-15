"""The agents page's master (the Windows client's SettingsViewModel.Master.cs): the mark, Make master, and the sync with
the master in the form under the table."""

from __future__ import annotations

from agents_tray.protocol.models import AgentKind, SeedItem, SyncChange, SyncChangeKind, SyncDirection, SyncReport
from presentation.settings.settings_fakes import MAIN, FakeSettingsActions, open_settings, run, settle, show, tile

RULES = SeedItem(key="claude-rules", relative_path="rules", is_folder=True)
SETTINGS = SeedItem(key="claude-settings", relative_path="settings.json", is_folder=False)
TEAM = tile("team", "Team", has_folder=True)
TOKEN = tile("work", "Work")
PREVIEW = SyncReport(
    changes=(
        SyncChange(item_key="claude-rules", path="rules/sql.md", kind=SyncChangeKind.ADDED),
        SyncChange(item_key="claude-settings", path="settings.json", kind=SyncChangeKind.REPLACED),
    ),
    items=(SETTINGS, RULES),
)


def test_the_master_is_marked_and_only_a_folder_that_is_not_the_master_can_become_one() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(master_error="A token has no folder")
        opened = open_settings(actions)
        show(opened, tiles=(MAIN, TEAM, TOKEN))
        view_model = opened.view_model

        assert [(row.id, row.master_text) for row in view_model.rows] == [
            ("main", view_model.t.master_badge),
            ("team", ""),
            ("work", ""),
        ]
        view_model.select_row("main")
        assert not view_model.can_make_master and not view_model.can_sync
        view_model.select_row("work")
        assert not view_model.can_make_master
        view_model.select_row("team")
        assert view_model.can_make_master and view_model.can_sync

        view_model.make_master()
        await settle()
        assert actions.named("set_master") == [(None, "team")]
        assert view_model.subscriptions_error == "A token has no folder" and view_model.has_subscriptions_error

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
        assert view_model.show_sync_form and not view_model.can_make_master
        assert sync.title == t.format_with(t.sync_title_from, "Main", "Team")
        assert actions.named("sync_preview") == [(None, "team", SyncDirection.FROM_MASTER, None)]
        # Rules are ticked at first, settings not: only the rules' change is listed.
        assert [choice.is_checked for choice in sync.choices] == [False, True]
        assert sync.changes == (f"{t.sync_added} · rules/sql.md",)
        sync.choices[1].toggle()
        assert sync.show_nothing and not sync.can_apply
        sync.choices[0].toggle()
        assert sync.changes == (f"{t.sync_replaced} · settings.json",) and sync.can_apply

        actions.sync_report = SyncReport(changes=PREVIEW.changes[1:], backup_folder="/data/sync-backups/1")
        sync.apply()
        await settle()
        assert actions.named("sync") == [(None, "team", SyncDirection.FROM_MASTER, (SETTINGS,))]
        assert sync.done == t.format_with(t.sync_done, 1, "/data/sync-backups/1")
        assert sync.close_text == t.close and not sync.can_apply

        sync.cancel()
        assert not view_model.show_sync_form and view_model.can_sync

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
        # "+" closes the sync and opens the folder form.
        view_model.add_row()
        await settle()
        assert not view_model.show_sync_form and view_model.show_folder_add_form
        assert view_model.add_folder.agent == AgentKind.CLAUDE

    run(scenario)
