"""A widget tree, a driver and an app made of plain objects, for the engine's tests (no gi)."""

from __future__ import annotations

import asyncio
import json
from collections.abc import Callable, Sequence
from dataclasses import dataclass, field
from pathlib import Path

from agents_toolkit.design.tray_icon_state import TrayIconState
from agents_toolkit.domain.hotkeys import KeyChord
from agents_toolkit.testengine import commands_app, commands_shell, commands_ui
from agents_toolkit.testengine.command_table import CommandTable
from agents_toolkit.testengine.dialogs import EngineDialogs
from agents_toolkit.testengine.driver import SelectOutcome
from agents_toolkit.testengine.engine import Engine
from agents_toolkit.testengine.errors import EngineError, RpcErrorCode
from agents_toolkit.testengine.journal import ActionJournal
from agents_toolkit.testengine.options import EngineOptions
from agents_toolkit.testengine.session import respond
from agents_toolkit.testengine.shell import EngineShell
from agents_toolkit.testengine.tree import Bounds, NodeFacts, OptionData


def _no_nodes() -> list[Node]:
    return []


@dataclass(eq=False)
class Node:
    """A control or a window of the fake tree."""

    type_name: str
    id: str | None = None
    children: list[Node] = field(default_factory=_no_nodes)
    visible: bool = True
    enabled: bool = True
    text: str | None = None
    label: str | None = None
    model: object | None = None
    state: dict[str, object] = field(default_factory=dict[str, object])
    options: tuple[OptionData, ...] | None = None
    bounds: Bounds | None = None
    window: bool = False
    parent: Node | None = None
    on_tap: Callable[[], None] | None = None


def node(type_name: str, automation_id: str | None = None, *children: Node, **values: object) -> Node:
    made = Node(type_name, automation_id, list(children))
    for name, value in values.items():
        setattr(made, name, value)
    for child in children:
        child.parent = made
    return made


def window(name: str, *children: Node) -> Node:
    return node("Window", name, *children, window=True)


class FakeTree:
    def __init__(self, *windows: Node) -> None:
        self.open = list(windows)

    def windows(self) -> Sequence[tuple[str, Node]]:
        return [(item.id or "window", item) for item in self.open]

    def children(self, node: Node) -> Sequence[Node]:
        return node.children

    def parent(self, node: Node) -> Node | None:
        return None if node.window else node.parent

    def is_window(self, node: Node) -> bool:
        return node.window

    def automation_id(self, node: Node) -> str | None:
        return node.id

    def visible_self(self, node: Node) -> bool:
        return node.window or node.visible

    def label_text(self, node: Node) -> str | None:
        return node.label

    def own_model(self, node: Node) -> object | None:
        return node.model

    def facts(self, node: Node) -> NodeFacts:
        return NodeFacts(node.type_name, node.text, node.enabled, node.bounds, node.state, node.options)


class FakeDriver:
    def __init__(self, tree: FakeTree, select: SelectOutcome = SelectOutcome.LISTED) -> None:
        self._tree = tree
        self._select = select
        self.done: list[tuple[str, str | None, object]] = []

    @property
    def tree(self) -> FakeTree:
        return self._tree

    def close_window(self, name: str) -> None:
        self.done.append(("close", name, ()))

    def window_infos(self) -> Sequence[dict[str, object]]:
        return [
            {"name": name, "title": name.title(), "page": None, "width": 380, "height": 400}
            for name, _window in self._tree.windows()
        ]

    async def next_turn(self) -> None:
        await asyncio.sleep(0)

    def tap(self, node: Node, button: str, taps: int) -> None:
        if node.on_tap is None:
            raise EngineError(RpcErrorCode.NOT_ACTIONABLE, f"{node.id} takes no click.")
        self.done.append(("tap", node.id, (button, taps)))
        node.on_tap()

    def hover(self, node: Node, leave: bool) -> None:
        self.done.append(("hover", node.id, leave))

    def fill(self, node: Node, text: str, submit: bool) -> None:
        node.text = text
        self.done.append(("fill", node.id, submit))

    def toggle(self, node: Node, value: bool | None) -> bool:
        current = node.state.get("isChecked") is True
        wanted = (not current) if value is None else value
        node.state["isChecked"] = wanted
        return wanted != current

    def select(self, node: Node, value: str) -> SelectOutcome:
        node.state["selectedValue"] = value
        self.done.append(("select", node.id, value))
        return self._select

    def window_content(self, name: str) -> Node:
        return next(item for window_name, item in self._tree.windows() if window_name == name)

    async def capture(self, node: Node, path: Path) -> Path:
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(b"png")
        return path


class FakeApp:
    def __init__(self) -> None:
        self.started = True
        self.loaded = True
        self.version: str | None = None
        self.state: TrayIconState | None = None
        self.exits = 0

    def icon_state(self) -> TrayIconState | None:
        return self.state

    async def exit(self) -> bool:
        self.exits += 1
        return True


class FakePlatform:
    def __init__(self) -> None:
        self.focused: list[int] = []

    async def focus_session(self, pid: int) -> bool:
        self.focused.append(pid)
        return False

    async def pick_folder(self, owner: object | None, initial: str) -> str | None:
        return "/native/folder"

    async def pick_file(self, owner: object | None) -> str | None:
        return "/native/file"

    async def record_hotkey(self) -> KeyChord | None:
        return None

    def cancel_hotkey_recording(self) -> None:
        return None


class FakeDialogs:
    async def alert(self, owner: object, title: str, message: str, cancel: str) -> None:
        return None

    async def confirm(self, owner: object, title: str, message: str, accept: str, cancel: str) -> bool:
        return True

    async def choose(
        self,
        owner: object,
        title: str,
        cancel: str,
        destruction: str | None,
        buttons: Sequence[str],
        message: str = "",
    ) -> str | None:
        return buttons[0] if buttons else cancel


@dataclass
class Rig:
    """An engine over the fake tree with every command registered."""

    engine: Engine[Node]
    commands: CommandTable
    driver: FakeDriver
    app: FakeApp
    platform: FakePlatform
    journal: ActionJournal

    async def call(self, method: str, params: object | None = None) -> dict[str, object]:
        request: dict[str, object] = {"jsonrpc": "2.0", "id": 1, "method": method}
        if params is not None:
            request["params"] = params
        message = await respond(json.dumps(request), self.commands)
        assert message is not None
        # Through the wire's JSON, as the client reads it.
        decoded: dict[str, object] = json.loads(json.dumps(message, default=str))
        return decoded

    def entries(self) -> list[dict[str, object]]:
        lines = self.journal.file_path.read_text(encoding="utf-8").splitlines()
        return [json.loads(line) for line in lines]


def rig(tmp_path: Path, tree: FakeTree, native: bool = False, select: SelectOutcome = SelectOutcome.LISTED) -> Rig:
    options = EngineOptions(tmp_path / "c", tmp_path / "artifacts", native)
    journal = ActionJournal(options.artifacts_dir)
    platform = FakePlatform()
    shell = EngineShell(platform, journal, native)
    dialogs = EngineDialogs(FakeDialogs(), journal, native)
    driver = FakeDriver(tree, select)
    app = FakeApp()
    engine = Engine(options, journal, driver, shell, dialogs, app)
    commands = CommandTable()
    commands_app.register(commands, engine)
    commands_ui.register(commands, engine)
    commands_shell.register(commands, engine)
    return Rig(engine, commands, driver, app, platform, journal)
