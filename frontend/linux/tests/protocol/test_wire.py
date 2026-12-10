from __future__ import annotations

import json
from datetime import UTC, datetime, timedelta, timezone
from pathlib import Path
from typing import Any, cast

import pytest

from agents_tray.protocol import _wire, models
from agents_tray.protocol._wire import DATETIME, TIMESPAN, WireError, enum_of, from_json, list_of, obj, to_json
from agents_tray.protocol.models import (
    Account,
    AgentKind,
    Hotkey,
    HotkeyModifiers,
    LaunchOutcomeFailed,
    LaunchOutcomeStarted,
    SwitchPlanUnsupported,
)

FIXTURES: dict[str, dict[str, Any]] = json.loads(
    (Path(__file__).parent.parent / "fixtures" / "protocol.json").read_text(encoding="utf-8")
)
_HELPERS = ("BOOL", "DATETIME", "FLOAT", "INT", "STR", "TIMESPAN", "dict_of", "enum_of", "list_of", "obj", "opt")


def _codec(expression: str) -> _wire.Codec[Any]:
    namespace = {**vars(models), **{name: getattr(_wire, name) for name in _HELPERS}}
    return cast(_wire.Codec[Any], eval(expression, {"__builtins__": {}}, namespace))


@pytest.mark.parametrize("name", sorted(FIXTURES))
def test_a_sample_comes_back_as_the_backend_wrote_it(name: str) -> None:
    fixture = FIXTURES[name]
    codec = _codec(fixture["codec"])

    value = from_json(codec, fixture["value"])

    assert to_json(codec, value) == fixture["value"]


def test_the_settings_sample_reads_into_typed_values() -> None:
    config = from_json(obj(models.AppConfig), FIXTURES["config"]["value"])

    assert config.language is models.Language.RU
    assert config.hotkeys.toggle_card == Hotkey(modifiers=HotkeyModifiers.WIN | HotkeyModifiers.ALT, key="A")
    assert config.tiles["work"].color is models.TileColor.TEAL
    assert config.history.hidden == ("/tmp/scratch",)


def test_an_ide_awaiting_its_restart_is_marked_and_the_mark_is_left_out_otherwise() -> None:
    sample = FIXTURES["apps"]["value"]["apps"][3]
    marked = {**sample, "restartPending": True}
    codec = obj(models.LaunchApp)

    assert from_json(codec, sample).restart_pending is None
    assert from_json(codec, marked).restart_pending is True
    assert to_json(codec, from_json(codec, marked)) == marked


def test_a_hierarchy_reads_each_case_by_its_kind() -> None:
    codec = models.LAUNCH_OUTCOME_CODEC

    assert from_json(codec, {"kind": "started"}) == LaunchOutcomeStarted()
    assert from_json(codec, {"kind": "failed", "error": "x"}) == LaunchOutcomeFailed(error="x")
    assert to_json(models.SWITCH_PLAN_CODEC, SwitchPlanUnsupported(reason=models.SwitchBlock.TOOL_MISSING)) == {
        "kind": "unsupported",
        "reason": "toolMissing",
    }


def test_an_unknown_kind_is_refused() -> None:
    with pytest.raises(WireError, match="unknown kind"):
        from_json(models.LAUNCH_OUTCOME_CODEC, {"kind": "exploded"})


def test_a_missing_value_reads_as_empty_and_a_null_is_left_out() -> None:
    account = from_json(obj(Account), {"id": "work", "name": "Work", "createdAt": "2026-12-01T10:00:00+00:00"})

    assert account.is_main is False
    assert account.agent is AgentKind.CLAUDE
    assert account.protected_token is None
    assert "protectedToken" not in cast(dict[str, object], to_json(obj(Account), account))


def test_a_value_of_the_wrong_shape_names_its_place() -> None:
    with pytest.raises(WireError, match=r"\$\[1\]: expected an integer"):
        from_json(list_of(_wire.INT), [1, "two"])


def test_dates_keep_their_offset_and_dotnet_s_seven_digits() -> None:
    value = from_json(DATETIME, "2026-12-07T18:25:13.5491234+03:00")

    assert value == datetime(2026, 12, 7, 18, 25, 13, 549123, tzinfo=timezone(timedelta(hours=3)))
    assert to_json(DATETIME, datetime(2026, 12, 7, 15, 0, tzinfo=UTC)) == "2026-12-07T15:00:00+00:00"
    assert from_json(DATETIME, "2026-12-07T15:00:00Z").tzinfo is UTC


def test_time_spans_use_the_constant_format() -> None:
    assert from_json(TIMESPAN, "1.02:03:04.5000000") == timedelta(days=1, hours=2, minutes=3, seconds=4.5)
    assert to_json(TIMESPAN, timedelta(minutes=-90)) == "-01:30:00"


def test_flags_are_names_joined_in_ascending_order() -> None:
    codec = enum_of(HotkeyModifiers)

    assert to_json(codec, HotkeyModifiers.SHIFT | HotkeyModifiers.CTRL) == "ctrl, shift"
    assert to_json(codec, HotkeyModifiers.NONE) == "none"
    assert from_json(codec, "win, alt") == HotkeyModifiers.WIN | HotkeyModifiers.ALT
