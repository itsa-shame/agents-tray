"""A window's or a control's tree as data: type, id, text, visible, enabled, bounds, children
(Services/Diagnostics/TreeDump.cs, Models/TreeDumpOptions.cs). With IDS_ONLY it keeps only the branches that lead to
identified controls (for error messages)."""

from __future__ import annotations

from dataclasses import dataclass

from agents_toolkit.testengine.tree import UiTree


@dataclass(frozen=True, slots=True)
class TreeDumpOptions:
    """include_hidden: controls that are not visible, and their children. only_identified: only the branches that
    lead to a control with an AutomationId."""

    include_hidden: bool
    only_identified: bool
    max_depth: int


FULL = TreeDumpOptions(include_hidden=True, only_identified=False, max_depth=64)
SHOWN = TreeDumpOptions(include_hidden=False, only_identified=False, max_depth=64)
IDS_ONLY = TreeDumpOptions(include_hidden=False, only_identified=True, max_depth=64)


def tree_dump[N](tree: UiTree[N], root: N, options: TreeDumpOptions) -> dict[str, object] | None:
    return _node(tree, root, options, 0)


def _node[N](tree: UiTree[N], node: N, options: TreeDumpOptions, depth: int) -> dict[str, object] | None:
    shown = tree.visible_self(node)
    if not shown and not options.include_hidden:
        return None
    children: list[dict[str, object]] = []
    if depth < options.max_depth:
        for child in tree.children(node):
            child_dump = _node(tree, child, options, depth + 1)
            if child_dump is not None:
                children.append(child_dump)
    automation_id = tree.automation_id(node)
    if options.only_identified and not automation_id and not children:
        return None
    facts = tree.facts(node)
    dumped: dict[str, object] = {"type": facts.type_name}
    if automation_id:
        dumped["id"] = automation_id
    if facts.text:
        dumped["text"] = facts.text
    if not shown:
        dumped["visible"] = False
    if not facts.enabled:
        dumped["enabled"] = False
    if not options.only_identified and facts.bounds is not None:
        dumped["bounds"] = facts.bounds.to_json()
    if children:
        dumped["children"] = children
    return dumped
