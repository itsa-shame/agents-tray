"""The settings' sheets over their editors (docs/settings-sheets/PLAN.md; the Windows client's SettingsSheetsTests):
the path of steps, the action on each step with the id of the page button it replaces, and what Cancel takes back."""

from __future__ import annotations

from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.presentation.settings.sheets.configuration_sheet import ConfigStep, ConfigurationSheet
from agents_toolkit.presentation.settings.sheets.versions_sheet import VersionsSheet, VersionsSheetKind, Waiting
from agents_toolkit.presentation.texts import Texts, texts_for
from agents_toolkit.protocol.models import Language
from presentation.settings.settings_fakes import open_settings, run, show

EN = texts_for(Language.EN)


def test_a_new_configuration_walks_its_steps_and_cancel_takes_the_draft_back() -> None:
    starts: list[str] = []
    restored: list[bool] = []
    name = ["Configuration 1"]
    sheet = ConfigurationSheet(
        EN,
        (SelectOption("\x01empty", "Empty configuration"), SelectOption("plan", "Plan  ·  --permission-mode plan")),
        "\x01empty",
        starts.append,
        lambda: restored.append(True),
        lambda: name[0],
    )
    closed: list[bool] = []
    sheet.closed.connect(lambda: closed.append(True))

    assert sheet.is_new and sheet.card_id == "config-sheet" and sheet.title == EN.new_configuration_title
    assert [row.id for row in sheet.start_rows] == ["config-start:empty", "config-start:plan"]
    assert sheet.start_rows[0].is_checked and not sheet.steps[1].can_go and not sheet.can_go_back
    sheet.choose_start("plan")
    sheet.choose_start("plan")
    assert starts == ["plan"] and sheet.start_rows[1].is_checked

    name[0] = " "
    assert not sheet.can_primary
    name[0] = "Plan"
    for _ in range(3):
        sheet.primary()
    assert sheet.step == ConfigStep.CHECK and sheet.steps[2].is_done
    assert sheet.primary_id == "config-done" and sheet.primary_text == EN.config_add and sheet.can_primary
    sheet.back()
    assert sheet.step == ConfigStep.VARIABLES and sheet.primary_id == "sheet-next"

    sheet.close()
    sheet.close()
    assert restored == [True] and closed == [True]


def test_an_edited_configuration_can_jump_to_a_step_and_done_keeps_the_draft() -> None:
    restored: list[bool] = []
    sheet = ConfigurationSheet(EN, (), None, lambda _start: None, lambda: restored.append(True), lambda: "Review")

    assert not sheet.is_new and sheet.start_rows == ()
    assert sheet.title == EN.format_with(EN.edit_configuration_title, "Review")
    assert sheet.steps[0].name == EN.config_step_name and sheet.steps[3].can_go
    sheet.go("Check")
    assert sheet.step == ConfigStep.CHECK and sheet.primary_text == EN.config_done

    sheet.primary()
    assert restored == [] and sheet.is_closed


def test_the_configuration_sheet_drafts_a_new_one_and_cancel_leaves_the_draft_as_it_was() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)
        view_model = opened.view_model
        before = [row.key for row in view_model.config_rows]

        view_model.add_config()
        sheet = view_model.sheet
        assert isinstance(sheet, ConfigurationSheet) and sheet.is_new
        assert len(view_model.config_rows) == len(before) + 1
        preset = sheet.start_rows[1]
        sheet.choose_start(preset.value)
        assert len(view_model.config_rows) == len(before) + 1
        assert view_model.config_name.startswith(preset.text.split("  ·  ")[0])

        sheet.close()
        assert not view_model.has_sheet and [row.key for row in view_model.config_rows] == before
        assert not view_model.can_apply

        view_model.add_config()
        kept = view_model.sheet
        assert isinstance(kept, ConfigurationSheet)
        for _ in range(4):
            kept.primary()
        assert not view_model.has_sheet and len(view_model.config_rows) == len(before) + 1 and view_model.can_apply

    run(scenario)


def test_an_install_sheet_runs_once_then_waits_for_the_scan() -> None:
    runs: list[bool] = []
    found: list[str | None] = [None]

    def run_install() -> Waiting:
        runs.append(True)
        return lambda: found[0]

    def title(t: Texts) -> str:
        return t.format_with(t.install_sheet_title, "Codex")

    sheet = VersionsSheet(VersionsSheetKind.INSTALL, EN, title, lambda: True, run_install)
    assert sheet.card_id == "install-sheet" and sheet.primary_id == "versions-install-run"
    assert sheet.primary_text == EN.versions_install_run and sheet.close_text == EN.cancel
    assert [step.key for step in sheet.steps] == ["Method", "Install"]

    sheet.primary()
    sheet.primary()
    assert runs == [True] and not sheet.is_choice_step and sheet.steps[1].is_current
    assert sheet.primary_text is None and sheet.busy_text == EN.versions_wait_install and sheet.close_text == EN.close

    found[0] = "Codex 0.172.0 is installed."
    sheet.refresh()
    assert sheet.done_text == found[0] and sheet.busy_text is None


def test_an_uninstall_sheet_is_the_question_and_cannot_run_while_its_plan_says_no() -> None:
    def title(t: Texts) -> str:
        return t.format_with(t.uninstall_title, "Claude")

    sheet = VersionsSheet(
        VersionsSheetKind.UNINSTALL,
        EN,
        title,
        lambda: False,
        lambda: lambda: None,
        "Claude at /home/user/.local/bin/claude is removed.",
    )

    assert sheet.title == "Uninstall Claude?"
    assert [step.key for step in sheet.steps] == ["Check", "Uninstall"]
    assert sheet.has_subject and sheet.primary_text == EN.uninstall_confirm and not sheet.can_primary
    assert sheet.primary_id == "versions-uninstall-run"
