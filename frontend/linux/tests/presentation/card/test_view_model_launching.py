""" "New agent" while an agent is on its way (CardViewModel.Launching.cs)."""

from __future__ import annotations

import dataclasses
from datetime import UTC, datetime, timedelta

from agents_toolkit.presentation.card.pending_launches import MAX_AGE
from agents_toolkit.presentation.card.view_model import CardViewModel
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import Language
from presentation.card.fakes import FakeActions, FakeSettings, FakeState, snapshot

EN = texts_for(Language.EN)
RU = texts_for(Language.RU)
START = datetime(2026, 12, 1, 12, 0, tzinfo=UTC)
LAUNCH = "0123456789abcdef0123456789abcdef"


def _card() -> tuple[CardViewModel, list[str]]:
    view_model = CardViewModel(FakeActions(), EN, False, False, FakeSettings(), True)
    view_model.apply(snapshot(), FakeState())
    names: list[str] = []
    view_model.watch_all(names.append)
    return view_model, names


def test_new_agent_looks_busy_from_the_answer_until_the_launch_settles() -> None:
    view_model, names = _card()
    idle_tip = view_model.new_agent_button_tip
    assert idle_tip == view_model.new_agent_tip and not view_model.is_launching

    view_model.launch_started(LAUNCH, START)

    assert view_model.is_launching
    assert view_model.new_agent_button_tip == EN.new_agent_opening
    assert names.count("is_launching") == 1 and names.count("new_agent_button_tip") == 1

    view_model.launch_settled(LAUNCH, START + timedelta(seconds=30))

    assert not view_model.is_launching
    assert view_model.new_agent_button_tip == idle_tip
    assert names.count("is_launching") == 2


def test_a_second_launch_keeps_it_busy_without_raising_again() -> None:
    view_model, names = _card()
    view_model.launch_started(LAUNCH, START)

    view_model.launch_started("another", START + timedelta(seconds=2))
    view_model.launch_settled(LAUNCH, START + timedelta(seconds=3))

    assert view_model.is_launching
    assert names.count("is_launching") == 1


def test_a_launch_settled_before_its_answer_never_looks_busy() -> None:
    view_model, names = _card()

    view_model.launch_settled(LAUNCH, START)
    view_model.launch_started(LAUNCH, START + timedelta(milliseconds=20))

    assert not view_model.is_launching
    assert "is_launching" not in names


def test_a_launch_never_settled_expires_and_a_new_backend_resets_them() -> None:
    view_model, _ = _card()
    view_model.launch_started(LAUNCH, START)

    view_model.expire_launches(START + MAX_AGE - timedelta(seconds=1))
    assert view_model.is_launching
    view_model.expire_launches(START + MAX_AGE)
    assert not view_model.is_launching

    view_model.launch_started("another", START + MAX_AGE)
    view_model.reset_launches()
    assert not view_model.is_launching


def test_the_busy_tooltip_follows_the_language() -> None:
    view_model, names = _card()
    view_model.launch_started(LAUNCH, START)
    names.clear()

    view_model.apply(snapshot(), FakeState())
    assert "new_agent_button_tip" not in names  # the same texts: nothing raised

    russian = dataclasses.replace(FakeState().config, language=Language.RU)
    view_model.apply(snapshot(), FakeState(config=russian))
    assert "new_agent_button_tip" in names
    assert view_model.new_agent_button_tip == RU.new_agent_opening
