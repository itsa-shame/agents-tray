"""The backend in another process (common/AgentsToolkit.Client/RemoteBackend.cs, RemoteState.cs).

A call to a backend that has gone connects again first (starting it, when the options name an executable), and the
state it then publishes replaces the mirror. `state.changed` fires before the call that made the change completes.
"""

from __future__ import annotations

import asyncio
import contextlib
import logging
from collections.abc import Mapping

from agents_toolkit.events import Event, Signal
from agents_toolkit.protocol import api
from agents_toolkit.protocol._wire import NONE, Codec, WireError, from_json, obj
from agents_toolkit.protocol.connector import BackendClientOptions, BackendConnector
from agents_toolkit.protocol.models import (
    AccountsState,
    AppConfig,
    BackendInfo,
    BackendWelcome,
    FoldersChange,
    HelperSilence,
    LaunchSettled,
    MachineProgress,
    MachinesChange,
    MemoryInfo,
    PublishedState,
    ScriptFailure,
    ServerSettings,
    ToolkitInfo,
    UntypedPrompt,
)
from agents_toolkit.protocol.rpc import BackendError, BackendErrorCode, RpcConnection

_log = logging.getLogger(__name__)


class BackendState:
    """The settings and subscriptions as the backend last published them, read without a call."""

    def __init__(self, welcome: BackendWelcome) -> None:
        self._state = welcome.state
        self._info = welcome.info
        self._build = welcome.build
        self.changed = Signal()

    @property
    def config(self) -> AppConfig:
        return self._state.config

    @property
    def accounts(self) -> AccountsState:
        """This computer's subscriptions, then every server's the backend has, each with its machine."""
        return self._state.accounts

    @property
    def servers(self) -> tuple[ServerSettings, ...]:
        """The own settings of each server whose subscriptions are listed."""
        return self._state.servers

    @property
    def info(self) -> BackendInfo:
        return self._info

    @property
    def build(self) -> str | None:
        """The backend's build (its welcome's): what an update puts on a server (the archives it carries are of it);
        None from a backend that did not say."""
        return self._build

    def publish(self, state: PublishedState, info: BackendInfo | None = None, build: str | None = None) -> None:
        self._state = state
        if info is not None:
            self._info = info
        if build is not None:
            self._build = build
        self.changed.emit()


class RemoteBackend:
    def __init__(self, connector: BackendConnector, connection: RpcConnection, welcome: BackendWelcome) -> None:
        self._connector = connector
        self._connection = connection
        self._connecting = asyncio.Lock()
        self._disposed = False
        self.state = BackendState(welcome)
        self.script_failed = Event[ScriptFailure]()
        self.helper_silent = Event[HelperSilence]()
        self.launch_settled = Event[LaunchSettled]()
        self.prompt_not_typed = Event[UntypedPrompt]()
        self.machines_progress = Event[MachineProgress]()
        """A step of a server's setup, update or clean as it goes (IMachinesApi.Progress)."""
        self.machines_changed = Event[MachinesChange]()
        """The stored servers changed (IMachinesApi.Changed)."""
        self.folders_changed = Event[FoldersChange]()
        """A folder mapping's state changed: every mapping, as folders.list gives them (IFoldersApi.Changed)."""
        self.memory_changed = Event[MemoryInfo]()
        """The shared memory's store changed: a download's progress, a start, a stop, a failure (IMemoryApi.Changed)."""
        self.toolkit_changed = Event[ToolkitInfo]()
        """The shared toolkit changed: a pass, its start, the setting (IToolkitApi.Changed)."""
        self.reconnected = Signal()
        """A backend that had gone was connected again: what the old one was doing (its launches) is gone with it."""
        self.machines = api.MachinesApi(self._call)
        self.sessions = api.SessionsApi(self._call)
        self.subscriptions = api.SubscriptionsApi(self._call)
        self.settings = api.SettingsApi(self._call)
        self.installations = api.InstallationsApi(self._call)
        self.launch = api.LaunchApi(self._call)
        self.folders = api.FoldersApi(self._call)
        self.browsers = api.BrowsersApi(self._call)
        self.memory = api.MemoryApi(self._call)
        self.toolkit = api.ToolkitApi(self._call)

    @classmethod
    async def connect(cls, options: BackendClientOptions, connector: BackendConnector | None = None) -> RemoteBackend:
        """Connects (starting the backend when the options say how) and mirrors its state."""
        connector = connector or BackendConnector(options)
        backend: RemoteBackend | None = None

        def on_notification(method: str, params: object) -> None:
            if backend is not None:
                backend.on_notification(method, params)

        connection, welcome = await connector.connect(on_notification)
        backend = cls(connector, connection, welcome)
        return backend

    async def shutdown(self, wait: float) -> None:
        """Asks the backend to exit (the tray quits) and lets the connection go; a silent one exits by itself."""
        try:
            if not self._connection.closed:
                await asyncio.wait_for(self._connection.call(api.EXIT, None, NONE), wait)
        except (BackendError, TimeoutError) as error:
            _log.info("backend: it did not confirm the exit (%s)", error)
        await self.close()

    async def close(self) -> None:
        self._disposed = True
        with contextlib.suppress(Exception):
            await self._connection.close()

    async def _call[T](self, method: str, params: Mapping[str, object] | None, result: Codec[T]) -> T:
        connection = await self._ready()
        return await connection.call(method, params, result)

    async def _ready(self) -> RpcConnection:
        """The connection, made again when the backend has gone."""
        if not self._connection.closed:
            return self._connection
        if self._disposed:
            raise BackendError(BackendErrorCode.UNAVAILABLE, "The client has closed its backend connection.")
        async with self._connecting:
            if not self._connection.closed:
                return self._connection
            _log.warning("backend: the connection was lost; connecting again")
            connection, welcome = await self._connector.connect(self.on_notification)
            self._connection = connection
            self.state.publish(welcome.state, welcome.info, welcome.build)
            self.reconnected.emit()
            return connection

    def on_notification(self, method: str, params: object) -> None:
        try:
            if method == api.STATE_CHANGED:
                self.state.publish(from_json(obj(PublishedState), params))
            elif method == api.SCRIPT_FAILED:
                self.script_failed.emit(from_json(obj(ScriptFailure), params))
            elif method == api.HELPER_SILENT:
                self.helper_silent.emit(from_json(obj(HelperSilence), params))
            elif method == api.LAUNCH_SETTLED:
                self.launch_settled.emit(from_json(obj(LaunchSettled), params))
            elif method == api.PROMPT_NOT_TYPED:
                self.prompt_not_typed.emit(from_json(obj(UntypedPrompt), params))
            elif method == api.MACHINES_PROGRESS:
                self.machines_progress.emit(from_json(obj(MachineProgress), params))
            elif method == api.MACHINES_CHANGED:
                self.machines_changed.emit(from_json(obj(MachinesChange), params))
            elif method == api.FOLDERS_CHANGED:
                self.folders_changed.emit(from_json(obj(FoldersChange), params))
            elif method == api.MEMORY_CHANGED:
                self.memory_changed.emit(from_json(obj(MemoryInfo), params))
            elif method == api.TOOLKIT_CHANGED:
                self.toolkit_changed.emit(from_json(obj(ToolkitInfo), params))
        except WireError:
            _log.exception("backend: a %s notification does not read", method)
