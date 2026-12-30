"""What the card and the settings do when their controls are used.

From UI/Components/Settings/ViewModels/ISettingsActions.cs and UI/Components/Card/ViewModels/ICardActions.cs.
Implemented by presentation.shell.agent_actions.AgentActions over the backend; what returns a value is asynchronous,
because the backend answers it. C#'s `void` members that start a call return at once here too (they spawn the work);
`Task` members are coroutines. A subscription's or an install's call names its machine (None = this computer); the
Machines page's calls are the machines' and folders' own (MachinesActions, FoldersActions; the Windows client's R7).
"""

from __future__ import annotations

from collections.abc import Mapping, Sequence
from typing import Protocol

from agents_toolkit.domain.hotkeys import KeyChord
from agents_toolkit.presentation.card.models import AccountRow, RecentRow, SessionRow
from agents_toolkit.presentation.folders.actions import FoldersActions
from agents_toolkit.presentation.machines.actions import MachinesActions
from agents_toolkit.presentation.shell.agent_actions_master import SyncAnswer
from agents_toolkit.protocol.models import (
    Account,
    AgentFeed,
    AgentInstall,
    AgentKind,
    BrowserInventory,
    BrowserKind,
    BrowserProfile,
    HelperInstallOutcome,
    HistoryFolders,
    InstallMethod,
    LaunchAppsSnapshot,
    MemoryImportChoice,
    MemoryImportGroup,
    MemoryImportResult,
    MemoryInfo,
    SeedItem,
    SettingsDraft,
    SwitchPlan,
    SyncDirection,
    TileLook,
    TileMode,
    ToolkitChangeInfo,
    ToolkitHistoryPageInfo,
    ToolkitInfo,
    ToolkitMergeResult,
    ToolkitPreviewInfo,
    ToolkitUndoResult,
    VersionChoices,
    VersionsSnapshot,
)


class SettingsActions(MachinesActions, FoldersActions, Protocol):
    async def apply_settings(self, draft: SettingsDraft) -> bool:
        """OK / Apply: saves the drafted changes (language, default subscription, folder, terminal…) at once. False
        when the backend refused them (the user was told)."""
        ...

    async def copy_token(self, token_id: str, entry: bool) -> bool:
        """Copies a saved token for the tray's MCP server, or (`entry`) the server with it as JSON; False when it did
        not get onto the clipboard."""
        ...

    async def pick_folder(self) -> str | None:
        """Lets the user pick a folder; None when cancelled. Nothing is saved."""
        ...

    async def rename_account(self, machine_id: str | None, account_id: str, name: str) -> str | None:
        """Renames a machine's subscription; the error text, or None when it was renamed."""
        ...

    async def remove_account(self, row: AccountRow) -> None:
        """Removes a subscription after asking (Codex, Antigravity: keep or delete its folder)."""
        ...

    async def seed_choices(
        self, machine_id: str | None, agent: AgentKind, shared_toolkit: bool = True
    ) -> tuple[SeedItem, ...]:
        """What the agent's master has to copy into a new subscription's folder; without the toolkit's kinds for a
        folder to be connected while the toolkit is on."""
        ...

    async def add_folder_account(
        self,
        machine_id: str | None,
        agent: AgentKind,
        name: str,
        items: Sequence[SeedItem],
        shared_memory: bool = True,
        shared_toolkit: bool = True,
    ) -> str | None:
        """Adds a subscription with a folder of its own, then opens its sign-in; the error text, or None when added."""
        ...

    def master_name(self, machine_id: str | None, agent: AgentKind) -> str:
        """The agent's master on the machine, as the forms name it; "" when none is listed."""
        ...

    async def set_master(self, machine_id: str | None, account_id: str) -> str | None:
        """Makes the subscription its agent's master; the error text, or None."""
        ...

    async def sync_preview(
        self, machine_id: str | None, account_id: str, direction: SyncDirection, items: Sequence[SeedItem] | None
    ) -> SyncAnswer:
        """What a sync with the master would change (`items` None: every item of the agent)."""
        ...

    async def sync(
        self, machine_id: str | None, account_id: str, direction: SyncDirection, items: Sequence[SeedItem]
    ) -> SyncAnswer:
        """Mirrors the chosen items between the subscription and the master, files replaced or removed backed up."""
        ...

    async def set_shared_memory(self, machine_id: str | None, account_id: str, connected: bool) -> str | None:
        """A subscription's Connect to common memory; the error text, or None when it is as asked."""
        ...

    def subscriptions_on(self, machine_id: str | None) -> tuple[Account, ...]:
        """The machine's subscriptions (None: this computer's), as the backend last published them."""
        ...

    def toolkit_enabled(self) -> bool:
        """The shared toolkit is on here: a new subscription is offered its switch."""
        ...

    async def toolkit_info(self) -> ToolkitInfo:
        """The shared toolkit as the last pass left it (toolkit.info); raises BackendError on a refusal."""
        ...

    async def toolkit_preview(
        self, machine_id: str | None, joining: str | None, choices: Mapping[str, str] | None
    ) -> ToolkitPreviewInfo:
        """What a merge would do (toolkit.mergePreview)."""
        ...

    async def enable_toolkit(self, choices: Mapping[str, str]) -> ToolkitMergeResult:
        """The first merge with the choices, then the setting (toolkit.enable)."""
        ...

    async def disable_toolkit(self) -> ToolkitInfo:
        """The setting off (toolkit.disable)."""
        ...

    async def resolve_toolkit(self, choices: Mapping[str, str]) -> ToolkitInfo:
        """The open conflicts settled (toolkit.resolve)."""
        ...

    async def set_shared_toolkit(
        self, machine_id: str | None, account_id: str, connected: bool, choices: Mapping[str, str] | None = None
    ) -> str | None:
        """A subscription's box on the Toolkit page (subscriptions.setSharedToolkit); the refusal in words, or None."""
        ...

    async def toolkit_history(self, before: str | None, limit: int, key: str | None = None) -> ToolkitHistoryPageInfo:
        """A page of the toolkit's history (toolkit.history)."""
        ...

    async def toolkit_change(self, record_id: str) -> ToolkitChangeInfo:
        """One change with each entry's diff (toolkit.change)."""
        ...

    async def restore_toolkit(self, record_id: str, key: str) -> ToolkitInfo:
        """An entry's value after the change, back everywhere (toolkit.restore)."""
        ...

    async def undo_toolkit(self, record_id: str) -> ToolkitUndoResult:
        """A change undone where nothing changed it since (toolkit.undo)."""
        ...

    async def clear_toolkit_history(self) -> ToolkitInfo:
        """The toolkit's history forgotten (toolkit.clearHistory)."""
        ...

    async def memory_info(self) -> MemoryInfo:
        """The shared memory's store as it stands, with its data folder's size; raises BackendError on a refusal."""
        ...

    async def set_memory_enabled(self, enabled: bool) -> MemoryInfo:
        """The setting saved and the store started or stopped; raises BackendError on a refusal."""
        ...

    async def clean_memory(self) -> MemoryInfo | None:
        """Asks first, then removes everything the store holds; None for a no; raises BackendError on a refusal."""
        ...

    def open_memory_browser(self) -> None:
        """Opens the memory browser in its window, or brings it forward (docs/memory-browser/PLAN.md)."""
        ...

    async def memory_import_preview(self) -> tuple[MemoryImportGroup, ...]:
        """What the agents' own memory here holds, by project and type; raises BackendError on a refusal."""
        ...

    async def import_memory(self, choices: Sequence[MemoryImportChoice]) -> MemoryImportResult:
        """The notes of the chosen groups written into the store; raises BackendError on a refusal."""
        ...

    async def list_browsers(self) -> BrowserInventory:
        """The browsers installed here and their profiles; none when the backend could not say."""
        ...

    def open_browser(self, profile: BrowserProfile) -> None:
        """The browser started on the profile; a failure is told."""
        ...

    async def create_browser_profile(
        self, browser: BrowserKind, agent: AgentKind, account_id: str
    ) -> BrowserProfile | None:
        """A new profile for the subscription (the browser started on it); a failure is told and gives None."""
        ...

    def sign_in(self, machine_id: str | None, agent: AgentKind) -> None:
        """Signs Codex or Antigravity in on the machine, in a terminal."""
        ...

    def open_add_subscription(self, machine_id: str | None, agent: AgentKind) -> None:
        """The Add subscription window for the agent, the machine offered first (the Subscriptions page's "+")."""
        ...

    def open_data_folder(self) -> None: ...

    async def launch_apps(self, fresh: bool) -> LaunchAppsSnapshot:
        """The launch methods this machine has (`fresh`: a new scan); raises BackendError when it cannot answer."""
        ...

    async def install_helper(self, app_id: str) -> HelperInstallOutcome:
        """Installs the tray's plugin into the IDE `app_id`."""
        ...

    async def automatic_terminal(self) -> str:
        """The terminal agents start in while none is set (the empty terminal field's hint)."""
        ...

    async def record_hotkey(self) -> KeyChord | None:
        """The next key combination, or None when cancelled (Linux: always None)."""
        ...

    def cancel_hotkey_recording(self) -> None: ...

    async def scan_versions(self, machine_id: str | None) -> VersionsSnapshot:
        """Every install of every agent and the freeze states, on the machine."""
        ...

    async def version_feed(self, machine_id: str | None, agent: AgentKind, refresh: bool) -> AgentFeed:
        """The versions an agent can be switched to: cached while fresh (unless refresh), else fetched; raises
        BackendError when the feed fails."""
        ...

    async def cached_version_feed(self, machine_id: str | None, agent: AgentKind) -> AgentFeed | None:
        """The cached version list, however old; None before the first fetch."""
        ...

    async def plan_switch(self, install: AgentInstall, version: str) -> SwitchPlan:
        """How the install would move to the version (the page shows the command or why it cannot)."""
        ...

    def switch_version(self, install: AgentInstall, version: str) -> None:
        """Opens a terminal moving the install to the version; a frozen agent's pinned version follows."""
        ...

    def pin_version(self, machine_id: str | None, agent: AgentKind, version: str) -> None:
        """ "Keep": the version the agent's updates are frozen at on the machine becomes `version`."""
        ...

    async def install_methods(self, machine_id: str | None, agent: AgentKind) -> tuple[InstallMethod, ...]:
        """The methods an agent without installs can be installed with on the machine, its own installer first."""
        ...

    async def plan_install(self, machine_id: str | None, agent: AgentKind, method: InstallMethod) -> SwitchPlan: ...

    def install_agent(self, machine_id: str | None, agent: AgentKind, method: InstallMethod) -> None:
        """Opens a terminal installing the agent with the method (`agents-toolkit-cli install`)."""
        ...

    async def plan_uninstall(self, install: AgentInstall) -> SwitchPlan: ...

    async def uninstall(self, install: AgentInstall) -> None:
        """Asks, then opens a terminal removing the install (`agents-toolkit-cli uninstall`)."""
        ...

    async def apply_freezes(self, choices: VersionChoices) -> None:
        """OK / Apply: writes the drafted freezes and keeps the versions they froze at."""
        ...

    async def apply_server_versions(self, machine_id: str, choices: VersionChoices) -> None:
        """OK / Apply: a server's drafted installs and freezes written there (its own settings, decision 4)."""
        ...


class CardActions(SettingsActions, Protocol):
    def new_agent_on(self, tile: AccountRow, folder: str | None) -> None:
        """Starts the tile's agent (Claude on that subscription) in the folder (the default folder when None)."""
        ...

    def cancel_launches(self, ids: Sequence[str]) -> None:
        """Gives up launches the card waits on: a server's call by its call id, a launch not opened yet by its id."""
        ...

    def resume(self, row: RecentRow) -> None: ...

    async def focus(self, row: SessionRow) -> None: ...

    async def stop(self, row: SessionRow) -> None: ...

    def set_subscription_view(self, view: TileMode) -> None:
        """The view menu under "+", or a limit reached: the subscriptions as tiles, icons or a list (saved)."""
        ...

    def set_subscription_launch(
        self, agent: AgentKind, account_id: str, app_id: str | None, machine_id: str | None = None
    ) -> None:
        """A tile's "Launch in": its own launch method, or None to follow the default (saved at once)."""
        ...

    def set_tile_look(self, machine_id: str | None, account_id: str, look: TileLook) -> None:
        """A tile's menu: hides the tile or changes its background (saved at once)."""
        ...

    def show_all_tiles(self) -> None:
        """ "Show hidden tiles" in the view menu: every hidden tile back in the card."""
        ...

    def toggle_pinned_session(self, row: RecentRow) -> None:
        """A recent session's pin: pins it to the top of Recent, or unpins it (saved at once)."""
        ...

    def set_history_folders(self, folders: HistoryFolders) -> None:
        """A history tab's menu: pins, unpins or hides a project folder (saved at once)."""
        ...

    def set_hidden_folders(self, folders: tuple[str, ...]) -> None:
        """The card's folder menu: a folder left out of "New agent in" (saved at once)."""
        ...
