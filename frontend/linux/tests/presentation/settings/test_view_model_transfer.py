"""The agents page's shared memory switch, the copy to another agent and a new subscription's sources (the Windows
client's SettingsViewModel.SharedMemory.cs and SettingsViewModel.Transfer.cs)."""

from __future__ import annotations

import dataclasses

from agents_tray.protocol.models import (
    AgentKind,
    SyncChangeKind,
    TransferChange,
    TransferKind,
    TransferNote,
    TransferNoteKind,
    TransferReport,
)
from presentation.settings.settings_fakes import (
    CODEX,
    MAIN,
    FakeSettingsActions,
    open_settings,
    run,
    saved_config,
    settle,
    show,
    tile,
)

TEAM = dataclasses.replace(tile("team", "Team", has_folder=True), shared_memory=False)
BOTH = (AgentKind.CLAUDE, AgentKind.CODEX)
ALL_KINDS = (TransferKind.SKILLS, TransferKind.RULES, TransferKind.SERVERS, TransferKind.INSTRUCTIONS)
NEW_FOLDER_KINDS = (TransferKind.SKILLS, TransferKind.RULES, TransferKind.SERVERS)
PREVIEW = TransferReport(
    changes=(
        TransferChange(
            kind=TransferKind.SKILLS,
            name="review",
            change=SyncChangeKind.ADDED,
            source_id="team",
            notes=(TransferNote(kind=TransferNoteKind.AGENT_ONLY_FIELDS, detail="allowed-tools"),),
        ),
        TransferChange(
            kind=TransferKind.SERVERS,
            name="feed",
            change=SyncChangeKind.ADDED,
            source_id="team",
            skipped=True,
            notes=(TransferNote(kind=TransferNoteKind.UNSUPPORTED),),
        ),
        TransferChange(kind=TransferKind.INSTRUCTIONS, name="", change=SyncChangeKind.REPLACED, source_id="team"),
    )
)


def test_a_subscription_of_this_computer_has_the_memory_switch_which_saves_at_once() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(memory_error="Not found")
        opened = open_settings(actions)
        show(opened, tiles=(MAIN, TEAM, CODEX), installed=BOTH)
        view_model = opened.view_model
        t = view_model.t
        assert not view_model.show_memory_connection

        view_model.select_row("main")

        assert view_model.show_memory_connection and view_model.is_memory_connected
        assert view_model.memory_connection_help == f"{t.memory_connect_help} {t.memory_connect_off}"

        view_model.select_row("team")
        assert not view_model.is_memory_connected

        view_model.toggle_memory_connection()
        await settle()

        assert actions.named("set_shared_memory") == [(None, "team", True)]
        assert view_model.subscriptions_error == "Not found"

    run(scenario)


def test_while_shared_memory_is_on_the_help_says_what_the_switch_does_and_codex_is_told_to_review_its_hooks() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened, saved_config(shared_memory=True), tiles=(MAIN, TEAM, CODEX), installed=BOTH)
        view_model = opened.view_model
        t = view_model.t

        view_model.select_row("main")
        assert view_model.memory_connection_help == t.memory_connect_help

        view_model.choose_agent_type(AgentKind.CODEX)
        view_model.select_row("codex")
        assert view_model.memory_connection_help == f"{t.memory_connect_help} {t.memory_connect_codex}"

    run(scenario)


def test_the_copy_lists_the_ticked_kinds_changes_then_copies_them_and_says_where_the_backup_went() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(transfer_report=PREVIEW)
        opened = open_settings(actions)
        show(opened, tiles=(MAIN, TEAM, CODEX), installed=BOTH)
        view_model = opened.view_model
        t = view_model.t
        assert not view_model.can_transfer
        view_model.select_row("team")
        assert view_model.can_transfer

        view_model.start_transfer()
        await settle()
        form = view_model.transfer

        # One subscription of another agent: it is the target at once.
        assert view_model.show_transfer_form and not view_model.can_transfer
        assert form.title == t.format_with(t.transfer_title, "Team")
        assert [(option.value, option.text) for option in form.targets] == [("codex", "Main (Codex)")]
        assert form.selected_target == "codex"
        assert form.help == t.format_with(t.transfer_help, "Team (Claude)", "Main (Codex)", "Codex")
        assert [choice.is_checked for choice in form.kinds] == [True, True, True, False]
        assert form.kinds[3].text == t.format_with(t.transfer_kind_instructions, "CLAUDE.md → AGENTS.md")
        assert actions.named("transfer_preview") == [(None, "codex", AgentKind.CODEX, ("team",), ALL_KINDS)]
        assert form.changes == (
            f"{t.sync_added} · {t.format_with(t.transfer_entry_skill, 'review')}",
            "    " + t.format_with(t.transfer_note_agent_only_fields, "Codex", "allowed-tools"),
            f"{t.transfer_skipped} · {t.format_with(t.transfer_entry_server, 'feed')}",
            "    " + t.format_with(t.transfer_note_unsupported, "Codex"),
        )
        assert form.can_apply

        # Only what is left out remains: nothing to copy.
        form.kinds[0].toggle()
        assert form.has_changes and not form.can_apply
        form.kinds[2].toggle()
        assert form.show_nothing
        form.kinds[3].toggle()
        assert form.changes == (f"{t.sync_replaced} · {t.transfer_entry_instructions}",) and form.can_apply
        form.kinds[3].toggle()
        form.kinds[0].toggle()
        form.kinds[2].toggle()

        actions.transfer_report = TransferReport(changes=PREVIEW.changes[:2], backup_folder="/data/sync-backups/2")
        form.apply()
        await settle()

        assert actions.named("transfer") == [(None, "codex", ("team",), NEW_FOLDER_KINDS)]
        assert form.done == t.format_with(t.transfer_done, 1, "/data/sync-backups/2")
        assert form.close_text == t.close and not form.can_apply

        form.cancel()
        assert not view_model.show_transfer_form and view_model.can_transfer

    run(scenario)


def test_a_preview_the_backend_refuses_is_told_in_the_form() -> None:
    async def scenario() -> None:
        opened = open_settings(FakeSettingsActions(transfer_error="That didn't work: no answer"))
        show(opened, tiles=(MAIN, TEAM, CODEX), installed=BOTH)
        view_model = opened.view_model
        view_model.select_row("team")

        view_model.start_transfer()
        await settle()

        assert view_model.transfer.error == "That didn't work: no answer"
        assert not view_model.transfer.can_apply

    run(scenario)


def test_a_new_subscription_lists_the_machine_s_subscriptions_as_sources_and_sends_the_ticked_ones() -> None:
    async def scenario() -> None:
        preview = TransferReport(
            changes=(
                TransferChange(kind=TransferKind.RULES, name="api", change=SyncChangeKind.ADDED, source_id="codex"),
            )
        )
        actions = FakeSettingsActions(transfer_report=preview, add_error="Enter a name")
        opened = open_settings(actions)
        show(opened, tiles=(MAIN, TEAM, CODEX), installed=BOTH, signed_in=BOTH)
        view_model = opened.view_model
        t = view_model.t

        view_model.add_row()
        await settle()
        form = view_model.add_folder

        assert view_model.show_folder_add_form
        assert [(source.id, source.text) for source in form.sources] == [
            ("main", "Main (Claude)"),
            ("team", "Team (Claude)"),
            ("codex", "Main (Codex)"),
        ]
        assert not any(source.is_checked for source in form.sources)
        assert form.show_memory and form.connect_memory
        assert not form.has_sources_preview and not form.show_sources_nothing

        form.sources[2].toggle()
        await settle()

        assert actions.named("transfer_preview") == [(None, None, AgentKind.CLAUDE, ("codex",), NEW_FOLDER_KINDS)]
        assert form.sources_preview == f"{t.sync_added} · {t.format_with(t.transfer_entry_rule, 'api')}"

        form.toggle_memory()
        form.confirm()
        await settle()

        assert actions.named("add_folder_extras") == [(("codex",), False)]

        form.sources[2].toggle()
        await settle()
        assert not form.has_sources_preview and not form.show_sources_nothing

    run(scenario)
