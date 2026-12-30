from __future__ import annotations

import json

import pytest

from agents_toolkit.testengine.errors import EngineError, RpcErrorCode
from agents_toolkit.testengine.rpc_params import RpcParams, UiTarget
from agents_toolkit.testengine.wait import WaitCondition, reached, wait_check
from testengine.fakes import FakeTree, node, window

ROW: dict[str, object] = {
    "text": None,
    "texts": ["Explaining the build", "80k of 200k · idle · home"],
    "model": {"Row.Working": False, "Row.Percent": 40.0, "Row.PercentText": "40%", "Row.Agent": "Claude"},
}


def condition(text: str) -> WaitCondition:
    return WaitCondition.from_params(RpcParams(json.loads(text)))


def test_values_are_found_through_nested_maps_and_dotted_keys() -> None:
    matching = condition('{"match":{"model.Row.Working":false,"model.Row.Percent":40,"model.Row.PercentText":"40%"}}')

    assert matching.values_match(ROW)
    assert not condition('{"match":{"model.Row.Working":true}}').values_match(ROW)
    assert not condition('{"match":{"model.Row.Missing":null}}').values_match(ROW)
    assert not condition('{"match":{"model.Row.Working":false}}').values_match(None)


def test_values_compare_as_csharp_did() -> None:
    props: dict[str, object] = {"model": {"Count": 3, "IsSet": True, "Name": None}}

    assert condition('{"match":{"model.Count":3.0}}').values_match(props)
    assert condition('{"match":{"model.Count":"3"}}').values_match(props)
    assert condition('{"match":{"model.IsSet":"True"}}').values_match(props)
    assert not condition('{"match":{"model.IsSet":1}}').values_match(props)
    assert condition('{"match":{"model.Name":null}}').values_match(props)
    assert not condition('{"match":{"model.Count":[3]}}').values_match(props)


def test_texts_match_exactly_or_in_part() -> None:
    assert condition('{"text":"Explaining the build"}').text_matches(ROW)
    assert condition('{"contains":"80k of 200k"}').text_matches(ROW)
    assert not condition('{"text":"Explaining"}').text_matches(ROW)
    assert condition("{}").text_matches(None)
    assert not condition('{"text":"x"}').text_matches(None)


def test_a_condition_reads_its_state_and_describes_itself() -> None:
    read = condition('{"state":"visible","contains":"idle","match":{"model.Row.Working":false}}')

    assert read.state == "visible"
    assert read.describe() == "visible containing 'idle' matching model.Row.Working=false"
    assert condition("{}").state == "attached"
    for bad in ('{"state":"gone"}', '{"match":[1]}'):
        with pytest.raises(EngineError) as error:
            condition(bad)
        assert error.value.code == RpcErrorCode.INVALID_PARAMS


@pytest.mark.parametrize(
    ("state", "found", "shown", "enabled", "expected"),
    [
        ("attached", True, False, False, True),
        ("detached", False, False, True, True),
        ("detached", True, True, True, False),
        ("visible", True, True, False, True),
        ("hidden", True, False, True, True),
        ("hidden", False, False, True, True),
        ("enabled", True, False, True, True),
        ("disabled", True, True, False, True),
        ("disabled", False, False, True, False),
        ("actionable", True, True, True, True),
        ("actionable", True, True, False, False),
    ],
)
def test_each_state_is_reached_as_csharp_reached_it(
    state: str, found: bool, shown: bool, enabled: bool, expected: bool
) -> None:
    assert reached(state, found, shown, enabled) is expected


def test_a_control_without_a_size_yet_is_visible_but_takes_no_click() -> None:
    # A window just shown: GTK has not laid it out, a click there would land nowhere (a menu opened in no area).
    assert reached("visible", True, True, True, laid_out=False)
    assert not reached("actionable", True, True, True, laid_out=False)


def test_a_check_looks_at_the_control_once() -> None:
    gear = node("CardButton", "card-settings", enabled=False)
    tree = FakeTree(window("card", gear))

    disabled = wait_check(tree, UiTarget.of("card-settings"), condition('{"state":"disabled"}'))
    missing = wait_check(tree, UiTarget.of("card-gone"), condition('{"state":"detached"}'))
    hidden = wait_check(tree, UiTarget.of("card-gone"), condition('{"state":"visible"}'))

    assert disabled.done
    assert disabled.props is not None and disabled.props["id"] == "card-settings"
    assert missing.done and missing.props is None
    assert not hidden.done
