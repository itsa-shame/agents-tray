"""The texts of the settings' agent versions page, Installations (UI/Resources/Texts.Versions.cs)."""

from __future__ import annotations

import posixpath
from collections.abc import Sequence

from agents_toolkit.presentation.text_base import Text, TextsBase
from agents_toolkit.protocol.models import AgentKind, InstallMethod, SwitchBlock

# The file of a Codex folder freezing writes; the help counts the folders by it.
_CODEX_CONFIG = "config.toml"


class VersionTexts(TextsBase):
    __slots__ = ()

    settings_versions = Text("SettingsVersions")
    installs_field = Text("InstallsField")
    column_tray = Text("ColumnTray")
    column_method = Text("ColumnMethod")
    column_version = Text("ColumnVersion")
    column_path = Text("ColumnPath")
    on_path_mark = Text("OnPathMark")
    installs_help = Text("InstallsHelp")
    rescan_tip = Text("RescanTip")
    agent_not_installed = Text("AgentNotInstalled")
    version_title = Text("VersionTitle")
    switch_field = Text("SwitchField")
    switch_button = Text("SwitchButton")
    switch_command_help = Text("SwitchCommandHelp")

    # An agent without installs: its install section (method, button, the command it runs); the agent select's mark.
    install_title = Text("InstallTitle")
    install_field = Text("InstallField")
    install_button = Text("InstallButton")
    install_recommended = Text("InstallRecommended")
    install_command_help = Text("InstallCommandHelp")
    not_installed_mark = Text("NotInstalledMark")

    # Uninstalling the selected install: what it runs or removes, why it cannot, and the question before it.
    uninstall_button = Text("UninstallButton")
    uninstall_command_help = Text("UninstallCommandHelp")
    uninstall_removes_help = Text("UninstallRemovesHelp")
    uninstall_system_package = Text("UninstallSystemPackage")
    uninstall_unknown = Text("UninstallUnknown")
    uninstall_title = Text("UninstallTitle")
    uninstall_text = Text("UninstallText")
    uninstall_confirm = Text("UninstallConfirm")

    # The card without any agent installed: no tiles and no launch line, the way to Installations instead.
    no_agents_title = Text("NoAgentsTitle")
    no_agents_text = Text("NoAgentsText")
    open_installations = Text("OpenInstallations")
    switch_agy_help = Text("SwitchAgyHelp")
    switch_same_version = Text("SwitchSameVersion")
    feed_latest = Text("FeedLatest")
    feed_stable = Text("FeedStable")
    feed_checked = Text("FeedChecked")
    feed_loading = Text("FeedLoading")
    feed_error = Text("FeedError")
    version_on_disk = Text("VersionOnDisk")
    version_installed = Text("VersionInstalled")
    switch_homebrew = Text("SwitchHomebrew")
    switch_system_package = Text("SwitchSystemPackage")
    switch_unknown = Text("SwitchUnknown")
    switch_tool_missing = Text("SwitchToolMissing")
    switch_still_updating = Text("SwitchStillUpdating")
    updates_title = Text("UpdatesTitle")
    freeze_updates = Text("FreezeUpdates")
    freeze_claude_help = Text("FreezeClaudeHelp")
    freeze_codex_help = Text("FreezeCodexHelp")
    freeze_agy_help = Text("FreezeAgyHelp")
    freeze_nothing = Text("FreezeNothing")
    updated_by_package_manager = Text("UpdatedByPackageManager")
    updated_by_user = Text("UpdatedByUser")
    frozen_drift = Text("FrozenDrift")
    switch_back = Text("SwitchBack")
    keep_version = Text("KeepVersion")
    codex_daemon = Text("CodexDaemon")
    method_native = Text("MethodNative")
    method_npm = Text("MethodNpm")
    method_bun = Text("MethodBun")
    method_legacy_local = Text("MethodLegacyLocal")
    method_homebrew = Text("MethodHomebrew")
    method_win_get = Text("MethodWinGet")
    method_system_package = Text("MethodSystemPackage")
    method_standalone = Text("MethodStandalone")
    method_script = Text("MethodScript")
    method_other = Text("MethodOther")
    search_words_versions = Text("SearchWordsVersions")

    def uninstall_block_text(self, block: SwitchBlock, tool: str | None) -> str:
        """Why the selected install cannot be removed from the app."""
        match block:
            case SwitchBlock.SYSTEM_PACKAGE:
                return self.uninstall_system_package
            case SwitchBlock.TOOL_MISSING:
                return self.format_with(self.switch_tool_missing, tool or "")
            case _:
                return self.uninstall_unknown

    def method_name(self, method: InstallMethod) -> str:
        """How an install got onto the machine, as the table names it."""
        names = {
            InstallMethod.NATIVE: self.method_native,
            InstallMethod.NPM: self.method_npm,
            InstallMethod.BUN: self.method_bun,
            InstallMethod.LEGACY_LOCAL: self.method_legacy_local,
            InstallMethod.HOMEBREW: self.method_homebrew,
            InstallMethod.WIN_GET: self.method_win_get,
            InstallMethod.SYSTEM_PACKAGE: self.method_system_package,
            InstallMethod.STANDALONE: self.method_standalone,
            InstallMethod.SCRIPT: self.method_script,
        }
        return names.get(method, self.method_other)

    def switch_block_text(self, block: SwitchBlock, tool: str | None) -> str:
        """Why an install cannot be switched from the app."""
        match block:
            case SwitchBlock.HOMEBREW_KEEPS_NEWEST:
                return self.switch_homebrew
            case SwitchBlock.SYSTEM_PACKAGE:
                return self.switch_system_package
            case SwitchBlock.TOOL_MISSING:
                return self.format_with(self.switch_tool_missing, tool or "")
            case _:
                return self.switch_unknown

    def freeze_help(self, agent: AgentKind, places: Sequence[str]) -> str:
        """What freezing writes for the agent, and where."""
        if not places:
            return self.freeze_nothing
        match agent:
            case AgentKind.CLAUDE:
                return self.format_with(self.freeze_claude_help, ", ".join(places))
            case AgentKind.CODEX:
                # Every Codex folder has its own files: the count here, the list in the line's tip.
                folders = sum(1 for place in places if posixpath.basename(place) == _CODEX_CONFIG)
                return self.format_with(self.freeze_codex_help, folders)
            case _:
                return self.format_with(self.freeze_agy_help, ", ".join(places))
