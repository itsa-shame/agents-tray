"""Resolves a UiTarget to exactly one control (Services/Ui/ElementFinder.cs).

Each id of the path is looked up among the descendants of what the previous id found (the first among the windows'
trees). Where several match and exactly one of them is shown, that one is meant (a view laid out twice, one hidden).
Nothing found and more than one found are errors that carry the trees, so a failed locator explains itself.
"""

from __future__ import annotations

from agents_toolkit.testengine import tree_dump
from agents_toolkit.testengine.errors import EngineError, RpcErrorCode
from agents_toolkit.testengine.rpc_params import UiTarget
from agents_toolkit.testengine.tree import UiTree, descendants, is_shown, path_of


def matches_id(automation_id: str | None, pattern: str) -> bool:
    """An id ending in `*` matches every id that starts with the rest (`install:*`), any other the id itself."""
    if not automation_id:
        return False
    if pattern.endswith("*"):
        return automation_id.startswith(pattern[:-1])
    return automation_id == pattern


def find[N](tree: UiTree[N], target: UiTarget) -> N:
    found = find_one(tree, target)
    if found is None:
        raise EngineError(RpcErrorCode.NOT_FOUND, f"Nothing matches {target}.", trees(tree, target))
    return found


def find_one[N](tree: UiTree[N], target: UiTarget) -> N | None:
    """The one control the target means, or None when none matches; more than one is an error."""
    matches = find_all(tree, target)
    if len(matches) <= 1:
        return matches[0] if matches else None
    shown = [match for match in matches if is_shown(tree, match)]
    if len(shown) == 1:
        return shown[0]
    paths = "; ".join(path_of(tree, match) for match in matches)
    raise EngineError(RpcErrorCode.AMBIGUOUS, f"{len(matches)} controls match {target}: {paths}.")


def find_all[N](tree: UiTree[N], target: UiTarget) -> list[N]:
    """Every control the path reaches (no error for none or several)."""
    scopes = _scopes(tree, target.window)
    for pattern in target.path:
        reached: dict[int, N] = {}
        for scope in scopes:
            for node in descendants(tree, scope):
                if matches_id(tree.automation_id(node), pattern):
                    reached.setdefault(id(node), node)
        scopes = list(reached.values())
    return scopes


def trees[N](tree: UiTree[N], target: UiTarget) -> dict[str, object]:
    """The windows' identified branches, for an error's data."""
    windows = {
        name: tree_dump.tree_dump(tree, window, tree_dump.IDS_ONLY)
        for name, window in tree.windows()
        if target.window is None or name == target.window
    }
    return {"windows": windows}


def _scopes[N](tree: UiTree[N], window_name: str | None) -> list[N]:
    windows = tree.windows()
    if window_name is None:
        return [window for _name, window in windows]
    named = [window for name, window in windows if name == window_name]
    if not named:
        opened = ", ".join(name for name, _window in windows)
        raise EngineError(RpcErrorCode.NOT_FOUND, f"No window '{window_name}'; open: {opened}.")
    return named
