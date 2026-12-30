"""The browsers of IBrowsersApi (docs/protocol/methods.md, Browsers): their samples, calls and the config's list."""

from __future__ import annotations

import asyncio
import json
from pathlib import Path
from typing import Any

from agents_toolkit.protocol import api
from agents_toolkit.protocol._wire import from_json, obj, to_json
from agents_toolkit.protocol.backend import RemoteBackend
from agents_toolkit.protocol.connector import BackendClientOptions, BackendConnector, Channel
from agents_toolkit.protocol.models import (
    AgentKind,
    AppConfig,
    BrowserInventory,
    BrowserKind,
    BrowserProfile,
    LaunchOutcomeFailed,
    LaunchOutcomeStarted,
    NewBrowserProfile,
    SettingsDraft,
    SubscriptionBrowser,
)
from support.fake_backend import FakeBackend, Handler, hello_answer, welcome

FIXTURES: dict[str, dict[str, Any]] = json.loads(
    (Path(__file__).parent.parent / "fixtures" / "protocol.json").read_text(encoding="utf-8")
)
WORK = BrowserProfile(browser=BrowserKind.CHROME, folder="Profile 2")


def _options() -> BackendClientOptions:
    return BackendClientOptions(
        instance_dir=Path("/home/user/.local/share/AgentsToolkit/backend"),
        client_name="agents-toolkit",
        executable=None,
        arguments=(),
        start_timeout=2.0,
        build="b1",
    )


async def _connect(backend: FakeBackend) -> RemoteBackend:
    async def open_channel(_: Path) -> Channel | None:
        return backend.channel

    return await RemoteBackend.connect(_options(), BackendConnector(_options(), open_channel, lambda _e, _a: None))


def _returns(value: object) -> Handler:
    return lambda _: value


def test_the_config_carries_each_subscription_s_profile_and_an_older_backend_without_the_list_still_reads() -> None:
    config = from_json(obj(AppConfig), FIXTURES["config"]["value"])
    without = {key: value for key, value in FIXTURES["config"]["value"].items() if key != "browsers"}

    assert config.browsers == (SubscriptionBrowser(account_id="work", profile=WORK),)
    assert from_json(obj(AppConfig), without).browsers == ()


def test_an_unknown_key_in_a_browser_value_still_reads() -> None:
    value = {"accountId": "work", "profile": {"browser": "edge", "folder": "Default", "extra": 1}, "later": True}

    entry = from_json(obj(SubscriptionBrowser), value)

    edge = BrowserProfile(browser=BrowserKind.EDGE, folder="Default")
    assert entry == SubscriptionBrowser(account_id="work", profile=edge)
    assert entry.key == "work"
    assert SubscriptionBrowser(account_id="main", profile=WORK, machine_id="build-server").key == "build-server/main"


def test_the_inventory_lists_each_browser_with_its_profiles() -> None:
    inventory = from_json(obj(BrowserInventory), FIXTURES["browsers"]["value"])

    (chrome,) = inventory.browsers
    assert chrome.browser is BrowserKind.CHROME
    assert [(profile.folder, profile.name, profile.has_claude_extension) for profile in chrome.profiles] == [
        ("Default", "Personal", False),
        ("Profile 2", "Work", True),
    ]


def test_a_new_profile_carries_the_profile_and_how_the_browser_started() -> None:
    created = from_json(obj(NewBrowserProfile), FIXTURES["new_profile"]["value"])
    failed = from_json(obj(NewBrowserProfile), {"outcome": {"kind": "failed", "error": "not installed"}})

    assert created.profile == BrowserProfile(browser=BrowserKind.EDGE, folder="AgentsToolkit-work")
    assert created.outcome == LaunchOutcomeStarted()
    assert failed == NewBrowserProfile(profile=None, outcome=LaunchOutcomeFailed(error="not installed"))
    assert "profile" not in to_json(obj(NewBrowserProfile), failed)  # type: ignore[operator]


def test_the_draft_sends_the_profiles_as_a_whole_and_leaves_them_out_when_unchanged() -> None:
    codec = obj(SettingsDraft)

    assert to_json(codec, SettingsDraft()) == {}
    assert to_json(codec, SettingsDraft(browsers=(SubscriptionBrowser(account_id="work", profile=WORK),))) == {
        "browsers": [{"accountId": "work", "profile": {"browser": "chrome", "folder": "Profile 2"}}]
    }
    assert to_json(codec, SettingsDraft(browsers=())) == {"browsers": []}


def test_each_browsers_call_sends_its_method_and_named_params() -> None:
    async def run() -> None:
        handlers = {
            "browsers.list": _returns(FIXTURES["browsers"]["value"]),
            "browsers.open": _returns({"kind": "started"}),
            "browsers.create": _returns(FIXTURES["new_profile"]["value"]),
        }
        backend = FakeBackend({api.HELLO: hello_answer(welcome()), **handlers})
        remote = await _connect(backend)

        listed = await remote.browsers.list()
        opened = await remote.browsers.open(WORK)
        created = await remote.browsers.create(BrowserKind.EDGE, AgentKind.CLAUDE, "work")

        sent = [(message["method"], message.get("params")) for message in backend.received[1:]]
        assert sent == [
            ("browsers.list", None),
            ("browsers.open", {"profile": {"browser": "chrome", "folder": "Profile 2"}}),
            ("browsers.create", {"browser": "edge", "agent": "claude", "accountId": "work"}),
        ]
        assert listed.browsers[0].profiles[1].has_claude_extension
        assert opened == LaunchOutcomeStarted()
        assert created.profile == BrowserProfile(browser=BrowserKind.EDGE, folder="AgentsToolkit-work")
        await remote.close()

    asyncio.run(run())
