"""The texts of Settings › Launch › Method, the tiles' launch method and the launch methods' messages
(UI/Resources/Texts.Methods.cs)."""

from __future__ import annotations

from agents_toolkit.domain import launch_methods
from agents_toolkit.presentation.text_base import Text, TextsBase
from agents_toolkit.protocol.models import LaunchApp, LaunchAppsSnapshot, LaunchHelperState


class MethodTexts(TextsBase):
    __slots__ = ()

    settings_method = Text("SettingsMethod")
    method_help = Text("MethodHelp")
    method_system_tag = Text("MethodSystemTag")
    method_plugin_missing = Text("MethodPluginMissing")
    method_plugin_outdated = Text("MethodPluginOutdated")
    method_plugin_installed = Text("MethodPluginInstalled")
    install_plugin = Text("InstallPlugin")
    update_plugin = Text("UpdatePlugin")
    installing_plugin = Text("InstallingPlugin")
    plugin_restart_note = Text("PluginRestartNote")
    restart_needed = Text("RestartNeeded")
    plugin_install_failed = Text("PluginInstallFailed")
    method_save_blocked = Text("MethodSaveBlocked")
    method_subscriptions_help = Text("MethodSubscriptionsHelp")
    method_default_choice = Text("MethodDefaultChoice")
    method_searching = Text("MethodSearching")
    method_scope_field = Text("MethodScopeField")
    method_scope_all = Text("MethodScopeAll")
    methods_field = Text("MethodsField")
    method_column_chosen = Text("MethodColumnChosen")
    column_plugin = Text("ColumnPlugin")
    method_plugin_needed = Text("MethodPluginNeeded")
    launch_method_menu = Text("LaunchMethodMenu")
    edit_launch_methods = Text("EditLaunchMethods")
    launch_method_tip = Text("LaunchMethodTip")
    console_app_name = Text("ConsoleAppName")
    linux_terminal_app_name = Text("LinuxTerminalAppName")
    app_missing_text = Text("AppMissingText")
    helper_missing_text = Text("HelperMissingText")
    helper_silent_text = Text("HelperSilentText")
    prompt_not_typed_title = Text("PromptNotTypedTitle")
    prompt_not_typed_text = Text("PromptNotTypedText")
    prompt_not_opened_text = Text("PromptNotOpenedText")
    copy_prompt = Text("CopyPrompt")
    open_method_settings = Text("OpenMethodSettings")
    search_words_method = Text("SearchWordsMethod")
    stop_action_field = Text("StopActionField")
    stop_action_help = Text("StopActionHelp")
    settings_mcp = Text("SettingsMcp")
    mcp_help = Text("McpHelp")
    search_words_mcp = Text("SearchWordsMcp")
    agent_sessions_field = Text("AgentSessionsField")
    agents_open_sessions = Text("AgentsOpenSessions")
    agents_run_headless = Text("AgentsRunHeadless")
    token_skill = Text("TokenSkill")
    agent_sessions_help = Text("AgentSessionsHelp")
    tokens_field = Text("TokensField")
    column_token_rights = Text("ColumnTokenRights")
    column_token_subscriptions = Text("ColumnTokenSubscriptions")
    add_token = Text("AddToken")
    remove_token = Text("RemoveToken")
    edit_token = Text("EditToken")
    copy_token = Text("CopyToken")
    copy_token_entry = Text("CopyTokenEntry")
    copy_token_entry_help = Text("CopyTokenEntryHelp")
    token_copied = Text("TokenCopied")
    token_not_copied = Text("TokenNotCopied")
    no_tokens = Text("NoTokens")
    tokens_help = Text("TokensHelp")
    token_allows_open = Text("TokenAllowsOpen")
    token_allows_send = Text("TokenAllowsSend")
    token_allows_headless = Text("TokenAllowsHeadless")
    token_no_subscriptions = Text("TokenNoSubscriptions")
    new_token_title = Text("NewTokenTitle")
    new_token_name = Text("NewTokenName")
    edit_token_title = Text("EditTokenTitle")
    agents_send_prompts = Text("AgentsSendPrompts")
    token_subscriptions_field = Text("TokenSubscriptionsField")
    token_taken_from = Text("TokenTakenFrom")
    token_name_taken = Text("TokenNameTaken")
    token_nothing_allowed = Text("TokenNothingAllowed")
    stop_close_tab = Text("StopCloseTab")
    stop_close_window = Text("StopCloseWindow")

    def app_name(self, app: LaunchApp) -> str:
        """An app's name as the settings and menus show it: the system's own, a few of ours worded here."""
        if app.id == launch_methods.CONSOLE:
            return self.console_app_name
        if app.id == launch_methods.LINUX_TERMINAL:
            return self.format_with(self.linux_terminal_app_name, app.name)
        return app.name

    def app_name_in(self, apps: LaunchAppsSnapshot, app_id: str) -> str:
        """The name of the app with `app_id` in `apps`, else the code itself."""
        app = launch_methods.find(apps, app_id)
        return self.app_name(app) if app is not None else app_id

    def helper_state_text(self, state: LaunchHelperState) -> str:
        """What the IDE's helper state says next to it on the Method page; "" for a terminal."""
        match state:
            case LaunchHelperState.MISSING:
                return self.method_plugin_missing
            case LaunchHelperState.OUTDATED:
                return self.method_plugin_outdated
            case LaunchHelperState.INSTALLED:
                return self.method_plugin_installed
            case _:
                return ""

    def method_default(self, app_name: str) -> str:
        """ "Default (Windows Terminal)": the subscriptions' choice that follows the default."""
        return self.format_with(self.method_default_choice, app_name)
