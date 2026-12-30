from __future__ import annotations

import enum
from datetime import UTC, datetime
from pathlib import PurePosixPath

from agents_toolkit.presentation.card.models import LimitLevel
from agents_toolkit.protocol.models import HotkeyAction, HotkeyModifiers, LimitWindow, TileColor
from agents_toolkit.testengine.rpc_json import camel, compact, dumps, enum_name, pascal


class Plain(enum.Enum):
    TWO_ROWS = 2


def test_names_follow_csharp() -> None:
    assert camel("element_type") == "elementType"
    assert camel("seq") == "seq"
    assert pascal("percent_text") == "PercentText"
    assert pascal("id") == "Id"


def test_an_enum_reads_as_its_csharp_member() -> None:
    assert enum_name(LimitWindow.FIVE_HOUR) == "FiveHour"
    assert enum_name(HotkeyAction.TOGGLE_CARD) == "ToggleCard"
    assert enum_name(TileColor.NONE) == "None"
    assert enum_name(LimitLevel.CAUTION) == "Caution"
    assert enum_name(Plain.TWO_ROWS) == "TwoRows"
    assert enum_name(HotkeyModifiers.CTRL) == "Ctrl"
    assert enum_name(HotkeyModifiers.NONE) == "None"
    assert enum_name(HotkeyModifiers.CTRL | HotkeyModifiers.ALT) == "Ctrl, Alt"


def test_an_anonymous_object_leaves_its_nulls_out_and_a_line_holds_any_value() -> None:
    assert compact(tooltip=None, sessions=2, badge=None) == {"sessions": 2}
    line = dumps({"text": "Русский", "when": datetime(2026, 1, 2, tzinfo=UTC), "at": PurePosixPath("/tmp/x")})
    assert line == '{"text":"Русский","when":"2026-01-02T00:00:00+00:00","at":"/tmp/x"}'
    assert dumps({"keys": ("a", "b"), "agent": LimitWindow.WEEKLY}) == '{"keys":["a","b"],"agent":"weekly"}'
