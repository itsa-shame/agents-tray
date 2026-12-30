from __future__ import annotations

import json

import pytest

from agents_toolkit.testengine.errors import EngineError, RpcErrorCode
from agents_toolkit.testengine.rpc_params import RpcParams, UiTarget


def params(text: str) -> RpcParams:
    return RpcParams(json.loads(text))


def test_a_target_is_an_id_or_a_window_and_a_path() -> None:
    short_form = params('{"target":"settings-ok"}').target()
    assert short_form.window is None
    assert short_form.path == ("settings-ok",)
    assert str(UiTarget.of("settings-ok")) == "settings-ok"

    target = params('{"target":{"window":"settings","path":["subscription:work","rename"]}}').target()
    assert target.window == "settings"
    assert target.path == ("subscription:work", "rename")
    assert str(target) == "settings: subscription:work > rename"

    by_id = params('{"target":{"id":"settings-ok"}}').target()
    assert by_id.window is None
    assert by_id.path == ("settings-ok",)


@pytest.mark.parametrize(
    "text",
    [
        "{}",
        '{"target":5}',
        '{"target":{"path":[]}}',
        '{"target":{"path":["ok", " "]}}',
        '{"target":{"window":"settings"}}',
        '{"target":{"path":["ok", 3]}}',
    ],
)
def test_a_bad_target_is_invalid_params(text: str) -> None:
    with pytest.raises(EngineError) as error:
        params(text).target()

    assert error.value.code == RpcErrorCode.INVALID_PARAMS


def test_values_are_read_with_their_types_checked() -> None:
    p = params('{"text":"hi","taps":2,"submit":true,"path":["A","B"],"none":null,"ratio":1.5}')

    assert p.string("text") == "hi"
    assert p.integer("taps", 1) == 2
    assert p.integer("missing", 1) == 1
    assert p.optional_bool("submit") is True
    assert p.optional_bool("none") is None
    assert p.optional_string("none") is None
    assert not p.has("none")
    assert p.strings("path") == ("A", "B")
    for read in (lambda: p.integer("text", 0), lambda: p.string("missing"), lambda: p.optional_bool("taps"),
                 lambda: p.integer("submit", 0), lambda: p.integer("ratio", 0), lambda: p.strings("text")):  # fmt: skip
        with pytest.raises(EngineError) as error:
            read()
        assert error.value.code == RpcErrorCode.INVALID_PARAMS


def test_params_that_are_no_object_read_as_empty() -> None:
    p = RpcParams([1, 2])

    assert p.optional_string("text") is None
    assert dict(p.raw) == {}
