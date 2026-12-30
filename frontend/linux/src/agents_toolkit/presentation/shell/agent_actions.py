"""What the card, the tray menu and the settings can do, over the backend (UI/Common/Shell/AgentActions.cs; the
machines of the Windows client's R7: a subscription's calls name its machine).

Failures are logged and told to the user; an action without a result starts its call (presentation.tasks.spawn) and
tells its outcome when it arrives. AgentActions satisfies presentation.shell.actions.CardActions (and so
SettingsActions). C#'s overloads have names of their own: NewAgent(tile, folder) is `new_agent_on`, NewAgent(folder,
agent) `new_agent_with`, ChooseFolderAsync(tile) `choose_folder_for`.
"""

from __future__ import annotations

import logging
from collections.abc import Sequence

from agents_toolkit.domain import accounts, agents, subscription_keys
from agents_toolkit.domain.config import default_folder
from agents_toolkit.domain.hotkeys import KeyChord
from agents_toolkit.presentation.card.models import AccountRow, RecentRow, SessionRow
from agents_toolkit.presentation.shell.agent_actions_browsers import BrowserActions
from agents_toolkit.presentation.tasks import spawn
from agents_toolkit.protocol.models import (
    AgentKind,
    AutomationPermission,
    HelperInstallOutcome,
    HelperSilence,
    HistoryFolders,
    Hotkey,
    HotkeyAction,
    Language,
    LaunchAppsSnapshot,
    LaunchRequest,
    PromptOutcome,
    ScriptFailure,
    SeedItem,
    SessionFocusOutcome,
    SessionStop,
    SessionStopOutcomeFailed,
    SettingsDraft,
    TerminalTarget,
    TileLook,
    TileMode,
    UntypedPrompt,
    is_local_machine,
)
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)

_NOT_HANDLED = SessionFocusOutcome(handled=False)
"""SessionFocusOutcome.NotHandled: a runner that could not be asked."""


class AgentActions(BrowserActions):
    """AgentActions(platform, backend, host, dialogs, installed_agents): see AgentActionsCore's constructor. The
    machines', folders', masters' and browsers' actions are its bases (agent_actions_machines.py,
    agent_actions_folders.py, agent_actions_master.py, agent_actions_browsers.py)."""

    def new_agent_on(self, tile: AccountRow, folder: str | None) -> None:
        """ "New agent" with a tile selected: its agent, on that subscription; a server that cannot be reached now says
        why instead (the folder menu's entries come here too)."""
        if not tile.is_available:
            spawn(
                self.info(self._texts.launch_error, tile.unavailable_text), _log, "launch: tell the unavailable server"
            )
            return
        self._launch(tile.new_agent_request(folder if folder is not None else default_folder(self._state.config)))

    async def apply_settings(self, draft: SettingsDraft) -> bool:
        """OK / Apply in the settings: saves every drafted change at once (the controller then registers changed
        shortcuts), then makes a drafted subscription its agent's default one. False when either was refused (told
        in a dialog)."""
        if not await self._try_change(lambda: self._backend.settings.apply(draft)):
            return False

        # A drafted default is a subscription key: its id here, machine/id on a server.
        choice = draft.default
        key = subscription_keys.split(choice.id) if choice is not None else None
        if (
            choice is not None
            and key is not None
            and agents.has_subscriptions(choice.agent)
            and accounts.default_for(self._state.accounts, choice.agent).key != choice.id
        ):
            return await self._apply(lambda: self._backend.subscriptions.set_default(key.machine_id, key.account_id))
        return True

    async def record_hotkey(self) -> KeyChord | None:
        return await self._platform.record_hotkey()

    def cancel_hotkey_recording(self) -> None:
        self._platform.cancel_hotkey_recording()

    def sign_in(self, machine_id: str | None, agent: AgentKind) -> None:
        """Signs the main Codex or Antigravity subscription of a machine in, in a terminal in the default folder: `codex
        login`, or `agy`, which asks to sign in on start (a server's through ssh there). The tile appears once the card
        sees the login."""
        self._launch(
            LaunchRequest(
                folder=default_folder(self._state.config),
                account_id=accounts.main_id_of(agent),
                agent=agent,
                sign_in=True,
                machine_id=None if is_local_machine(machine_id) else machine_id,
            )
        )

    def resume(self, row: RecentRow) -> None:
        """A Claude session resumes on the default subscription while it is on the session's machine (else that
        machine (else that
        machine's main one); a Codex or Antigravity one in the folder of the subscription that holds it. A server's
        session resumes on that server through the local folder its copy is of (the launch finds the copy by the
        mapping); one whose folder is no longer mapped says so instead of launching (U20)."""
        folder = row.resume_folder
        if folder is None:
            texts = self._texts
            spawn(
                self.info(texts.launch_error, texts.format_with(texts.resume_not_mapped, row.cwd)),
                _log,
                "resume: tell the unmapped folder",
            )
            return
        # A session in a subscription's own folder resumes there, one of the agent's own folder on its main one.
        account_id = row.account_id if row.account_id is not None else accounts.main_id_of(row.agent)
        self._launch(
            LaunchRequest(
                folder=folder,
                account_id=account_id,
                resume_session_id=row.session_id,
                agent=row.agent,
                sign_in=False,
                machine_id=row.machine_id,
            )
        )

    async def focus(self, row: SessionRow) -> None:
        """The session's runner first (it brings its own terminal forward where it can); else the window is looked for
        here (AgentActions.FocusAsync). A server's session goes its own way (_focus_server_session)."""
        if not row.is_local:
            await self._focus_server_session(row)
            return
        outcome = await self._ask_runner(row.machine_id, row.pid)
        await self._bring_forward(row, row.pid, outcome.handled)

    async def _focus_server_session(self, row: SessionRow) -> None:
        """A server's session: attached again when detached (a launch: its failure told, "New agent" busy until it
        settles); else its local runner selects its terminal, or names its own process here (local_pid), whose window
        is looked for as a session's of this computer. The server's pid is never looked for here (another process)."""
        if row.detached:
            await self._watch_launch(self._backend.sessions.attach(row.machine_id, row.pid))
            return
        outcome = await self._ask_runner(row.machine_id, row.pid)
        if outcome.handled or outcome.local_pid is None:
            _log.info(
                "focus: server %s pid %s %s",
                row.machine_id,
                row.pid,
                "brought forward" if outcome.handled else "shown by no terminal here",
            )
            return
        await self._bring_forward(row, outcome.local_pid, False)

    async def _bring_forward(self, row: SessionRow, pid: int, handled: bool) -> None:
        """The window of `pid` looked for here unless its runner already brought it forward; told when not found."""
        try:
            focused = handled or await self._platform.focus_session(pid)
        except (OSError, RuntimeError):
            _log.exception("focus: pid %s", pid)
            focused = False

        _log.info(
            "focus: pid %s %s through %s",
            pid,
            "brought forward" if focused else "not found",
            "its runner" if handled else "a window search",
        )
        if not focused:
            await self.info(self._texts.window_not_found, row.title)

    async def _ask_runner(self, machine_id: str | None, pid: int) -> SessionFocusOutcome:
        try:
            return await self._backend.sessions.focus(machine_id, pid)
        except BackendError as error:
            _log.warning("focus: the runner of pid %s could not be asked: %s", pid, error)
            return _NOT_HANDLED

    def open_folder(self, folder: str | None) -> None:
        if not folder:
            spawn(self.info(self._texts.action_error, ""), _log, "open folder: tell")
            return

        spawn(self._tell(self._backend.launch.open_folder(folder), self._texts.action_error), _log, "open folder")

    async def stop(self, row: SessionRow) -> None:
        texts = self._texts
        if not await self._confirm(texts.stop_title, texts.format_with(texts.stop_text, row.title), texts.stop_session):
            return

        try:
            outcome = await self._backend.sessions.stop(
                SessionStop(
                    pid=row.pid,
                    proc_start=row.proc_start,
                    started_at=row.started_at,
                    session_id=row.session_id,
                    machine_id=row.machine_id,
                )
            )
            match outcome:
                case SessionStopOutcomeFailed(error=failure):
                    await self.info(self._texts.action_error, failure)
                case _:
                    pass
        except BackendError as error:
            _log.exception("stop: pid %s", row.pid)
            await self.info(self._texts.action_error, error.message)

    async def rename_account(self, machine_id: str | None, account_id: str, name: str) -> str | None:
        """Renames a machine's subscription; the error text, or None when it was renamed and saved."""
        try:
            result = await self._backend.subscriptions.rename(machine_id, account_id, name)
            return None if result.error is None else self._texts.error_text(result.error)
        except BackendError as error:
            _log.exception("accounts: could not save")
            return f"{self._texts.action_error}: {error.message}"

    async def rename_main(self, machine_id: str | None, agent: AgentKind, name: str) -> str | None:
        """The agent's main subscription on the machine under another name; the error text, or None."""
        return await self.rename_account(machine_id, accounts.main_id_of(agent), name)

    async def remove_account(self, row: AccountRow) -> None:
        """Removes a subscription after asking; for one with a folder of its own the answer also says whether its
        folder goes too."""
        if row.has_folder:
            await self._remove_folder_account(row)
            return

        texts = self._texts
        if await self._confirm(
            texts.remove_title, texts.format_with(texts.remove_text, row.name), texts.remove_account
        ):
            await self._apply(lambda: self._backend.subscriptions.remove(row.machine_id, row.id))

    async def seed_choices(
        self, machine_id: str | None, agent: AgentKind, shared_toolkit: bool = True
    ) -> tuple[SeedItem, ...]:
        """What the agent's master on the machine has to copy into a new subscription's folder; without the
        toolkit's kinds for a folder to be connected while the toolkit is on (`shared_toolkit`)."""
        try:
            return await self._backend.subscriptions.seed_choices(machine_id, agent, shared_toolkit)
        except BackendError:
            _log.exception("accounts: could not read the %s folder", agents.code(agent))
            return ()

    async def add_folder_account(
        self,
        machine_id: str | None,
        agent: AgentKind,
        name: str,
        items: Sequence[SeedItem],
        shared_memory: bool = True,
        shared_toolkit: bool = True,
    ) -> str | None:
        """Adds a subscription with a folder of its own: creates the folder with the chosen items copied from the
        master (and the status line); saves it (`shared_memory`: Connect to common memory; `shared_toolkit`:
        Connect to shared toolkit), then opens its sign-in there (`claude auth login`, `codex login`;
        `agy`, which asks on start). Returns the error text, or None when it was added."""
        try:
            result = await self._backend.subscriptions.add_with_folder(
                machine_id, agent, name, tuple(items), shared_memory, shared_toolkit
            )
        except BackendError as error:
            _log.exception("accounts: could not set up the %s folder", agents.code(agent))
            return f"{self._texts.action_error}: {error.message}"

        if result.error is not None:
            return self._texts.error_text(result.error)
        if result.value is None or not result.value.accounts:
            # C# reads result.Value!.Accounts[^1] (an accepted change always carries the new state).
            _log.error("accounts: the %s subscription was added without the new state", agents.code(agent))
            return self._texts.action_error

        self._launch(
            LaunchRequest(
                folder=default_folder(self._state.config),
                account_id=result.value.accounts[-1].id,
                agent=agent,
                sign_in=True,
                machine_id=None if is_local_machine(machine_id) else machine_id,
            )
        )
        return None

    def set_tile_look(self, machine_id: str | None, account_id: str, look: TileLook) -> None:
        """A tile's menu: hides the tile or sets its background (tile_looks)."""
        self._change(lambda: self._backend.settings.set_tile_look(machine_id, account_id, look))

    def toggle_pinned_session(self, row: RecentRow) -> None:
        """A recent session's pin (pinned_sessions): to the top of Recent, or off it."""
        self._change(lambda: self._backend.settings.toggle_pinned_session(row.to_session()))

    def set_history_folders(self, folders: HistoryFolders) -> None:
        """A history tab's menu (history_folders): pins, unpins or hides a project folder."""
        self._change(lambda: self._backend.settings.set_history_folders(folders))

    def set_hidden_folders(self, folders: tuple[str, ...]) -> None:
        """The card's folder menu (settings.setHiddenFolders): a folder left out of "New agent in"."""
        self._change(lambda: self._backend.settings.set_hidden_folders(folders))

    def show_all_tiles(self) -> None:
        """The view menu's "Show hidden tiles": every hidden tile back, backgrounds kept."""
        self._change(self._backend.settings.show_all_tiles)

    def set_subscription_view(self, view: TileMode) -> None:
        """The subscriptions as tiles, icons or a list (general_settings.subscription_view)."""
        self._change(lambda: self._backend.settings.set_subscription_view(view))

    def open_data_folder(self) -> None:
        spawn(self._tell(self._backend.launch.open_data_folder(), self._texts.action_error), _log, "open data folder")

    async def copy_token(self, token_id: str, entry: bool) -> bool:
        try:
            text = await self._backend.settings.agent_token(token_id)
        except BackendError as error:
            _log.warning("settings: a token was not copied: %s", error)
            return False
        return self.copy_secret(text.entry if entry else text.token)

    async def pick_folder(self) -> str | None:
        with self._host.hold_open():
            owner = self._host.picker_owner
            if owner is None:
                return None
            return await self._platform.pick_folder(owner, default_folder(self._state.config))

    def new_agent(self, folder: str | None) -> None:
        """The default agent (an installed one, agents.launch_default) on its default subscription."""
        self.new_agent_with(folder, agents.launch_default(self._state.config.default_agent, self._installed_agents()))

    def new_agent_with(self, folder: str | None, agent: AgentKind) -> None:
        """The agent on its default subscription, on that subscription's machine (a server's starts there)."""
        account = self._default_account(agent)
        self._launch(
            LaunchRequest(
                folder=folder if folder is not None else default_folder(self._state.config),
                account_id=account.id,
                agent=agent,
                sign_in=False,
                machine_id=account.machine_id,
            )
        )

    async def choose_folder(self) -> None:
        """The tray menu's "Choose folder…": the default agent there."""
        folder = await self.pick_folder()
        if folder is not None:
            self.new_agent(folder)

    async def choose_folder_for(self, tile: AccountRow) -> None:
        """The card's folder menu's "Choose folder…": the tile's agent there."""
        folder = await self.pick_folder()
        if folder is not None:
            self.new_agent_on(tile, folder)

    def pin_folder(self, folder: str | None) -> None:
        """ "Default folder": new agents always start in `folder` (config defaultFolder); None = in the last folder."""
        self._change(lambda: self._backend.settings.pin_folder(folder))

    async def choose_pinned_folder(self) -> None:
        """ "Default folder" → "Choose folder…": pins the picked folder."""
        folder = await self.pick_folder()
        if folder is not None:
            self.pin_folder(folder)

    def set_hotkey(self, action: HotkeyAction, hotkey: Hotkey | None) -> None:
        """Saves a global shortcut (None clears it); the controller registers the new set."""
        self._change(lambda: self._backend.settings.set_hotkey(action, hotkey))

    def use_account(self, row: AccountRow) -> None:
        """ "Default agent" in the settings: its agent becomes the default agent, and a subscription that agent's
        default one."""
        self._select_agent(row.agent)
        if agents.has_subscriptions(row.agent) and accounts.default_for(self._state.accounts, row.agent).key != row.key:
            spawn(
                self._apply(lambda: self._backend.subscriptions.set_default(row.machine_id, row.id)),
                _log,
                "accounts: set default",
            )

    def set_language(self, language: Language) -> None:
        self._change(lambda: self._backend.settings.set_language(language))

    def set_terminal(self, terminal: TerminalTarget) -> None:
        """Windows Terminal: new agents and resumed sessions in a new window or a tab of the last one."""
        self._change(lambda: self._backend.settings.set_terminal(terminal))

    async def automatic_terminal(self) -> str:
        """The Linux terminal agents start in while none is set: what an empty terminal field picks."""
        try:
            return await self._backend.launch.automatic_terminal()
        except BackendError:
            _log.exception("launch: could not find a terminal")
            return ""

    def tell_script_failure(self, failure: ScriptFailure) -> None:
        """macOS: osascript could not open Terminal (the backend's launch.scriptFailed notification). C# dispatched to
        the UI thread; here the notification already arrives on the main loop."""
        texts = self._texts
        match failure.permission:
            case AutomationPermission.DENIED:
                title, message = texts.terminal_not_allowed, texts.terminal_not_allowed_text
            case AutomationPermission.NO_ANSWER:
                title, message = texts.terminal_no_answer, texts.terminal_no_answer_text
            case _:
                title, message = texts.launch_error, failure.error
        spawn(self.info(title, message), _log, "launch: tell the failed osascript")

    async def launch_apps(self, fresh: bool) -> LaunchAppsSnapshot:
        """The apps the backend found (the card and the settings read them); raises BackendError when it cannot."""
        return await self._backend.launch.apps(fresh)

    async def install_helper(self, app_id: str) -> HelperInstallOutcome:
        return await self._backend.launch.install_helper(app_id)

    def set_subscription_launch(
        self, agent: AgentKind, account_id: str, app_id: str | None, machine_id: str | None = None
    ) -> None:
        """A tile's "Launch in": its own method (an app's code), or None to follow the default; saved at once (here,
        also for a server's subscription)."""
        self._change(lambda: self._backend.settings.set_subscription_launch(machine_id, agent, account_id, app_id))

    def tell_helper_silent(self, silence: HelperSilence, apps: LaunchAppsSnapshot | None) -> None:
        """An IDE launch no plugin took (the backend's launch.helperSilent notification)."""
        texts = self._texts
        name = texts.app_name_in(apps, silence.app_id) if apps is not None else silence.app_id
        spawn(
            self.info(texts.launch_error, texts.format_with(texts.helper_silent_text, name)),
            _log,
            "launch: tell the silent helper",
        )

    def tell_prompt_not_typed(self, untyped: UntypedPrompt) -> None:
        """The prompt of a session an agent asked for did not get into its input (the backend's launch.promptNotTyped
        notification): told, with the prompt to copy."""
        spawn(self._offer_prompt(untyped), _log, "launch: offer the prompt that was not typed")

    async def _offer_prompt(self, untyped: UntypedPrompt) -> None:
        texts = self._texts
        opened = untyped.outcome != PromptOutcome.NOT_OPENED
        message = texts.format_with(
            texts.prompt_not_typed_text if opened else texts.prompt_not_opened_text,
            agents.display_name(untyped.agent),
            untyped.folder,
        )
        if await self._confirm(texts.prompt_not_typed_title, message, texts.copy_prompt):
            self.copy_text(untyped.prompt)

    async def _remove_folder_account(self, row: AccountRow) -> None:
        """Remove and keep the folder, remove and delete it, or cancel; a folder that cannot go is reported, the
        subscription is gone either way."""
        texts = self._texts
        keep = texts.format_with(texts.folder_keep, agents.display_name(row.agent))
        with self._host.hold_open():
            choice = await self._dialogs.choose(
                self._host.dialog_owner(),
                texts.format_with(texts.folder_remove_title, row.name),
                texts.cancel,
                texts.folder_delete,
                (keep,),
            )

        delete_folder = choice == texts.folder_delete
        if not delete_folder and choice != keep:
            return

        await self._apply(lambda: self._backend.subscriptions.remove(row.machine_id, row.id))
        if not delete_folder or accounts.find(self._state.accounts, row.id, row.machine_id) is not None:
            return

        try:
            await self._backend.subscriptions.delete_folder(row.machine_id, row.agent, row.id)
        except BackendError as error:
            _log.exception("accounts: could not delete the subscription folder")
            await self.info(
                self._texts.action_error, self._texts.format_with(self._texts.folder_not_deleted, error.message)
            )

    def _select_agent(self, agent: AgentKind) -> None:
        """Makes `agent` the one "New agent" starts (saved in the settings)."""
        self._change(lambda: self._backend.settings.set_default_agent(agent))
