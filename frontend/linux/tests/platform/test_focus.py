from __future__ import annotations

from collections.abc import Sequence

from agents_toolkit.platform.focus import focus, parent_from_stat, window_owner, window_pids


def test_the_window_pids_come_from_hyprctl_s_json() -> None:
    assert window_pids('[{"pid": 412, "class": "kitty"}, {"pid": -1}, {"class": "x"}, {"pid": "7"}]') == {412}
    assert window_pids("not json") == set()
    assert window_pids('{"pid": 1}') == set()


def test_the_parent_is_read_after_the_last_parenthesis() -> None:
    assert parent_from_stat("4242 (claude (dev) x) S 4100 4242 4100 0") == 4100
    assert parent_from_stat("1 (systemd) S 0") is None
    assert parent_from_stat("garbage") is None


def test_the_window_owner_is_the_nearest_ancestor_with_a_window() -> None:
    parents = {500: 400, 400: 300, 300: 1}

    assert window_owner(500, {300}, parents.get) == 300
    assert window_owner(500, {500}, parents.get) == 500
    assert window_owner(500, {999}, parents.get) is None


def test_focus_asks_hyprctl_for_the_owner_s_window() -> None:
    calls: list[list[str]] = []

    def runner(command: Sequence[str]) -> tuple[bool, str]:
        calls.append(list(command))
        return (True, '[{"pid": 300}]') if command[1] == "clients" else (True, "ok\n")

    assert focus(500, runner, {500: 400, 400: 300}.get)
    assert calls[-1] == ["hyprctl", "dispatch", "focuswindow", "pid:300"]
