"""The controls: `windows`, `query`, `queryAll`, `tree`, `click`, `hover`, `fill`, `toggle`, `select`, `waitFor`,
`screenshot`, `window.close` (Commands/UiCommands.cs)."""

from __future__ import annotations

import asyncio
from datetime import UTC, datetime

from agents_toolkit.testengine import tree_dump
from agents_toolkit.testengine.command_table import CommandTable
from agents_toolkit.testengine.driver import SelectOutcome
from agents_toolkit.testengine.element_props import element_props
from agents_toolkit.testengine.engine import Engine
from agents_toolkit.testengine.errors import EngineError, RpcErrorCode, bad_params
from agents_toolkit.testengine.finder import find, find_all, find_one
from agents_toolkit.testengine.rpc_json import compact
from agents_toolkit.testengine.rpc_params import RpcParams, UiTarget
from agents_toolkit.testengine.wait import WaitCondition, wait_check

DEFAULT_TIMEOUT_MS = 5000
POLL_INTERVAL = 0.05
OPTION_PREFIX = "select-option:"
"""SelectOption.IdOf: the AutomationId of an option's row in an open list."""
_BAD_FILE_CHARS = frozenset("/\\\0")


def option_id(value: str) -> str:
    return OPTION_PREFIX + value


def register[N](table: CommandTable, engine: Engine[N]) -> None:
    commands = _UiCommands(engine)
    (
        table.add("windows", commands.windows)
        .add("query", commands.query)
        .add("queryAll", commands.query_all)
        .add("tree", commands.tree)
        .add("click", commands.click)
        .add("hover", commands.hover)
        .add("fill", commands.fill)
        .add("toggle", commands.toggle)
        .add("select", commands.select)
        .add("waitFor", commands.wait_for)
        .add("screenshot", commands.screenshot)
        .add("window.close", commands.close_window)
    )


class _UiCommands[N]:
    def __init__(self, engine: Engine[N]) -> None:
        self._engine = engine
        self._driver = engine.driver

    async def windows(self, _params: RpcParams) -> object:
        return [compact(**info) for info in self._driver.window_infos()]

    async def close_window(self, params: RpcParams) -> object:
        """What the title bar's close button does: the window may ask first and stay."""
        self._driver.close_window(params.string("window"))
        return None

    async def query(self, params: RpcParams) -> object:
        tree = self._driver.tree
        node = find_one(tree, params.target())
        return element_props(tree, node) if node is not None else None

    async def query_all(self, params: RpcParams) -> object:
        tree = self._driver.tree
        return [element_props(tree, node) for node in find_all(tree, params.target())]

    async def tree(self, params: RpcParams) -> object:
        tree = self._driver.tree
        options = tree_dump.FULL if params.optional_bool("hidden") else tree_dump.SHOWN
        window = params.optional_string("window")
        if window is None and params.has("target"):
            return tree_dump.tree_dump(tree, find(tree, params.target()), options)
        return {
            name: tree_dump.tree_dump(tree, node, options)
            for name, node in tree.windows()
            if window is None or name == window
        }

    async def click(self, params: RpcParams) -> object:
        button = params.optional_string("button") or "primary"
        if button not in ("primary", "secondary"):
            raise bad_params(f"'button' must be primary or secondary, not '{button}'.")
        taps = params.integer("taps", 1)
        if taps not in (1, 2):
            raise bad_params("'taps' must be 1 or 2.")
        args: dict[str, object] = {"button": button, "taps": taps}
        return await self._engine.act(params.target(), "click", args, lambda node: self._driver.tap(node, button, taps))

    async def hover(self, params: RpcParams) -> object:
        """The pointer over the control (`{"leave": true}`: away from it), as a mouse resting on it."""
        leave = params.optional_bool("leave") is True
        return await self._engine.act(
            params.target(), "hover", {"leave": leave}, lambda node: self._driver.hover(node, leave)
        )

    async def fill(self, params: RpcParams) -> object:
        text = params.string("text")
        submit = params.optional_bool("submit") is True
        args: dict[str, object] = {"text": text, "submit": submit}
        return await self._engine.act(params.target(), "fill", args, lambda node: self._driver.fill(node, text, submit))

    async def toggle(self, params: RpcParams) -> object:
        value = params.optional_bool("value")

        def do(node: N) -> None:
            self._driver.toggle(node, value)

        return await self._engine.act(params.target(), "toggle", {"value": value}, do)

    async def select(self, params: RpcParams) -> object:
        value = params.string("value")
        target = params.target()
        outcomes: list[SelectOutcome] = []

        def do(node: N) -> None:
            outcomes.append(self._driver.select(node, value))

        after = await self._engine.act(target, "select", {"value": value}, do)
        outcome = outcomes[0] if outcomes else SelectOutcome.PICKED
        option_args: dict[str, object] = {"button": "primary", "taps": 1, "option": value}
        window = target.window or _text(after.get("window"))
        if outcome is SelectOutcome.LISTED:
            # Picked in the control's own list: journaled as the click on the option's row a person makes next.
            self._engine.journal_action(
                "click", option_args, None, None, target=option_id(value), element_type="SelectOption", window=window
            )
            return after
        if outcome is SelectOutcome.OPENED:
            # An app-drawn list is open now: the option's row is tapped like a person would.
            await self._engine.act(
                UiTarget(window, (option_id(value),)),
                "click",
                option_args,
                lambda option: self._driver.tap(option, "primary", 1),
            )
            return element_props(self._driver.tree, find(self._driver.tree, target))
        return after

    async def wait_for(self, params: RpcParams) -> object:
        """Waits until the target meets the condition; answers the control's properties (null when none is there)."""
        target = params.target()
        condition = WaitCondition.from_params(params)
        timeout_ms = params.integer("timeoutMs", DEFAULT_TIMEOUT_MS)
        loop = asyncio.get_running_loop()
        deadline = loop.time() + timeout_ms / 1000
        while True:
            check = wait_check(self._driver.tree, target, condition)
            if check.done:
                return check.props
            if loop.time() >= deadline:
                break
            await asyncio.sleep(POLL_INTERVAL)
        raise EngineError(
            RpcErrorCode.TIMEOUT,
            f"{target} did not become {condition.describe()} within {timeout_ms} ms.",
            compact(last=check.props),
        )

    async def screenshot(self, params: RpcParams) -> object:
        name = params.optional_string("name") or "shot-" + datetime.now(UTC).strftime("%H%M%S-%f")[:-3]
        if not name or any(char in _BAD_FILE_CHARS for char in name):
            raise bad_params("'name' must be a plain file name.")
        path = self._engine.options.artifacts_dir / "screenshots" / (name + ".png")
        if params.has("target"):
            node = find(self._driver.tree, params.target())
        else:
            node = self._driver.window_content(params.string("window"))
        saved = await self._driver.capture(node, path)
        return {"path": str(saved)}


def _text(value: object) -> str | None:
    return value if isinstance(value, str) else None
