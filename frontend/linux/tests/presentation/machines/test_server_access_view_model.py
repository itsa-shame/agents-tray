"""The question before an agent starts on a server (docs/server-access/PLAN.md): what is offered, what is ticked, the
answer."""

from __future__ import annotations

import dataclasses

from agents_toolkit.presentation.machines.server_access_view_model import ServerAccessViewModel
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import Language, OfferedServer, ServerAccessAnswer, ServerAccessOffer

EN = texts_for(Language.EN)
NOTHING = ServerAccessAnswer(servers=(), guides=False, memory=False, agent_sessions=False)
OFFER = ServerAccessOffer(
    machine_id="build-box",
    servers=(OfferedServer(name="docs", has_secrets=False), OfferedServer(name="tracker", has_secrets=True)),
    guides=4,
    memory=True,
    agent_sessions=True,
    last=NOTHING,
)


def test_nothing_is_ticked_at_first_and_a_server_with_a_key_says_so() -> None:
    model = ServerAccessViewModel(OFFER, "build box", EN)

    assert model.title == "What build box may have"
    assert [(choice.text, choice.detail) for choice in model.servers] == [("docs", ""), ("tracker", EN.access_secret)]
    assert [choice.name for choice in model.others] == ["access-guides", "access-memory", "access-sessions"]
    assert model.others[0].text == "Skills, rules and subagents: 4"
    assert model.answer() == NOTHING


def test_the_last_answer_is_ticked_and_a_change_goes_into_the_new_one() -> None:
    last = ServerAccessAnswer(servers=("docs",), guides=True, memory=False, agent_sessions=False)
    model = ServerAccessViewModel(dataclasses.replace(OFFER, last=last), "build box", EN)
    given: list[ServerAccessAnswer] = []
    model.confirmed.connect(given.append)

    model.servers[1].toggle()
    model.others[0].toggle()
    model.others[1].toggle()
    model.confirm()

    assert given == [ServerAccessAnswer(servers=("docs", "tracker"), guides=False, memory=True, agent_sessions=False)]


def test_what_this_computer_has_not_on_is_not_offered() -> None:
    model = ServerAccessViewModel(dataclasses.replace(OFFER, guides=0, memory=False), "build box", EN)

    assert [choice.name for choice in model.others] == ["access-sessions"]
