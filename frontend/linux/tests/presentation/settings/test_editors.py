"""The forms and the configuration's row editors (Editors/*.cs)."""

from __future__ import annotations

from agents_tray.domain import known_flags
from agents_tray.presentation.settings.editors import AddFolderEditor, RenameEditor, SeedChoice
from agents_tray.presentation.settings.row_editors import EnvRowEditor, FlagRowEditor
from agents_tray.presentation.texts import texts_for
from agents_tray.protocol.models import AgentKind, EnvVariable, Language, LaunchArgument, SeedItem

T = texts_for(Language.EN)
MCP = SeedItem(key="agy-mcp", relative_path="mcp_config.json", is_folder=False)


def nothing() -> None:
    pass


async def confirm() -> None:
    pass


def flag_editor(flag: str, value: str | None, changes: list[str]) -> FlagRowEditor:
    spec = known_flags.find(AgentKind.CLAUDE, flag)
    return FlagRowEditor(spec, flag, value, "help", "dangerous", lambda: changes.append(flag), lambda _: None)


def test_a_flag_takes_the_editor_its_kind_needs() -> None:
    changes: list[str] = []
    switch = flag_editor("--dangerously-skip-permissions", "x", changes)
    choice = flag_editor("--effort", "max", changes)
    text = flag_editor("--model", None, changes)
    other = FlagRowEditor(None, "--custom", "1", "", "dangerous", nothing, lambda _: None)

    assert (switch.is_switch, switch.is_dangerous, switch.tip) == (True, True, "help (dangerous)")
    assert switch.to_argument() == LaunchArgument(flag="--dangerously-skip-permissions", value=None)
    assert (choice.is_choice, choice.selected_choice, len(choice.choices)) == (True, "max", 5)
    assert (text.is_text, text.is_known, text.tip, text.to_argument().value) == (True, True, "help", None)
    assert (other.is_custom, other.is_dangerous, other.to_argument().value) == (True, False, "1")


def test_editing_a_flag_reports_to_the_page_once_per_change() -> None:
    changes: list[str] = []
    heard: list[str] = []
    choice = flag_editor("--effort", "max", changes)
    choice.watch_all(heard.append)

    choice.choose_value("low")
    choice.choose_value("low")
    choice.value = "none of them"
    choice.flag = "  --effort  "

    assert changes == ["--effort", "--effort"]
    assert choice.selected_choice is None
    assert heard == ["value", "selected_choice", "value", "selected_choice"]


def test_a_variable_trims_its_name_and_reports_edits() -> None:
    changes: list[None] = []
    selected: list[EnvRowEditor] = []
    row = EnvRowEditor(False, "", "", "", lambda: changes.append(None), selected.append)

    row.name = " MY_VAR "
    row.value = "1"
    row.select()
    row.is_selected = True

    assert row.to_variable() == EnvVariable(name="MY_VAR", value="1")
    assert (row.is_custom, row.is_selected, len(changes), selected) == (True, True, 2, [row])


def test_the_folder_form_takes_the_agent_s_texts_and_offers_what_to_copy() -> None:
    form = AddFolderEditor(confirm, nothing, nothing)
    heard: list[str] = []
    form.watch_all(heard.append)

    form.reset(AgentKind.ANTIGRAVITY, T, (SeedChoice(MCP, T.seed_name(MCP)),), "Main")

    assert form.agent == AgentKind.ANTIGRAVITY and not form.can_use_token
    assert form.has_warning and form.title == T.agy_add_title
    assert form.copy_field == T.format_with(T.agy_copy_field, "Main")
    assert form.nothing_text == T.agy_seed_nothing and form.help == T.agy_add_help
    assert form.chosen == (MCP,)
    form.choices[0].toggle()
    assert form.chosen == ()
    assert {"choices", "has_choices", "title", "has_warning"} <= set(heard)


def test_a_rename_editor_says_when_it_has_an_error() -> None:
    saves: list[None] = []
    editor = RenameEditor(lambda: saves.append(None), nothing)

    editor.error = "Taken"
    editor.save()
    editor.cancel()

    assert editor.has_error and saves == [None]
    editor.error = None
    assert not editor.has_error
