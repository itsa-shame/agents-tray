from __future__ import annotations

import enum
from collections.abc import Callable
from dataclasses import dataclass, field
from datetime import UTC, datetime

from agents_toolkit.presentation.card.items import AccountItem, RowCommands, SessionItem
from agents_toolkit.presentation.card.models import AccountRow, LimitLevel, LimitRow, SessionRow
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import AgentKind, Language, LimitWindow
from agents_toolkit.testengine.model_props import MAX_VALUES, model_props


class Kind(enum.Enum):
    CLAUDE = 1


@dataclass(frozen=True)
class Row:
    title: str
    working: bool
    percent: float
    agent: Kind


@dataclass(frozen=True)
class Commands:
    focus: Callable[[], None] | None = None


class Texts:
    """Like the app's texts: a class with many strings, not part of what a row shows."""

    @property
    def working(self) -> str:
        return "working"


@dataclass(frozen=True)
class Item:
    row: Row
    commands: Commands
    t: Texts
    count: int
    _hidden: str = "private"
    missing: str | None = None
    tags: tuple[str, ...] = field(default=("a",))

    @property
    def is_busy(self) -> bool:
        return self.row.working

    @property
    def broken(self) -> str:
        raise LookupError("not today")


def test_plain_values_and_those_of_held_records_are_read_commands_and_classes_are_not() -> None:
    item = Item(Row("Explaining the build", True, 40.0, Kind.CLAUDE), Commands(), Texts(), 3)

    model = model_props(item)

    assert model["Row.Title"] == "Explaining the build"
    assert model["Row.Working"] is True
    assert model["Row.Percent"] == 40.0
    assert model["Row.Agent"] == "Claude"
    assert model["Count"] == 3
    assert model["IsBusy"] is True
    assert not any(key.startswith(("Commands", "T.")) for key in model)
    assert "T" not in model
    assert "Hidden" not in model and "_hidden" not in model
    assert "Missing" not in model and "Tags" not in model and "Broken" not in model


def test_a_session_row_reads_as_the_specs_match_it() -> None:
    texts = texts_for(Language.EN)
    row = SessionRow(
        pid=42,
        proc_start=None,
        started_at=datetime(2026, 12, 1, 9, 30, tzinfo=UTC),
        session_id="11111111-2222-4333-8444-555555555555",
        title="Explaining the build",
        details="80k of 200k · idle · home",
        working=False,
        has_percent=True,
        percent=40.0,
        percent_text="40%",
        warn=False,
        cwd="/home/user/site",
        agent=AgentKind.CODEX,
    )

    model = model_props(SessionItem(row, _commands(), texts))

    assert model["Row.Working"] is False
    assert model["Row.HasPercent"] is True
    assert model["Row.PercentText"] == "40%"
    assert model["Row.Title"] == "Explaining the build"
    assert model["Row.SessionId"] == "11111111-2222-4333-8444-555555555555"
    assert model["Row.Agent"] == "Codex"
    assert model["Row.StartedAt"] == "2026-12-01T09:30:00+00:00"
    assert "Row.ProcStart" not in model


def test_a_tile_reads_its_row_and_its_own_properties() -> None:
    limit = LimitRow(label="5h", percent=41, percent_text="41%", reset_text="", level=LimitLevel.NORMAL)
    weekly = LimitRow(
        label="Week", percent=22, percent_text="22%", reset_text="", level=LimitLevel.NORMAL, window=LimitWindow.WEEKLY
    )
    row = AccountRow(
        id="main",
        name="Main",
        plan="Max 5x",
        is_default=True,
        can_remove=False,
        limits=(limit, weekly),
        no_data_text=None,
        updated_text="",
        plan_name="Max 5x",
    )

    model = model_props(AccountItem(row, True, _commands(), texts_for(Language.EN)))

    assert model["Row.Id"] == "main"
    assert model["Row.IsDefault"] is True
    assert model["Row.LaunchName"] == "Claude · Main"
    assert model["Row.PlanName"] == "Max 5x"
    assert model["IsSelected"] is True
    assert model["RingsText"] == "41% · 22%"
    assert "Row.NoDataText" not in model
    assert len(model) <= MAX_VALUES


def _commands() -> RowCommands:
    def nothing(*_args: object) -> None:
        return None

    return RowCommands(nothing, nothing, nothing, nothing, nothing, nothing, nothing, nothing, nothing)
