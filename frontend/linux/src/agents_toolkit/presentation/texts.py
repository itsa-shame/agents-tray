"""Every text the app shows, in English (the default) and Russian (UI/Resources/Texts.cs, SettingsTexts.cs).

The texts are the tables in `strings_en.py` and `strings_ru.py`, by the resource names of the MAUI UI's Strings.resx
and Strings.ru.resx (the reference list), kept in step by hand; each property reads the text under its name. The
language is the app's own setting, not the system's: `texts_for(language)` gives that language's `Texts`,
`state_texts(state)` the one the backend's settings choose. A text holding `{0}` is a .NET composite format: fill it
with `format_with`, or use the method of the same area that does. The areas of C#'s partial class are mixins here:
`ConfigurationTexts` (text_configurations.py), `VersionTexts` (text_versions.py), `MethodTexts` (text_methods.py),
`MachineTexts` (text_machines.py), `FolderTexts` (text_folders.py) and `SubscriptionTexts` (text_subscriptions.py).
"""

from __future__ import annotations

from typing import NamedTuple, Protocol

from agents_toolkit.presentation import plural
from agents_toolkit.presentation.strings_en import STRINGS as ENGLISH_STRINGS
from agents_toolkit.presentation.strings_ru import STRINGS as RUSSIAN_STRINGS
from agents_toolkit.presentation.text_base import Text
from agents_toolkit.presentation.text_configurations import ConfigurationTexts
from agents_toolkit.presentation.text_folders import FolderTexts
from agents_toolkit.presentation.text_machines import MachineTexts
from agents_toolkit.presentation.text_memory import MemoryTexts
from agents_toolkit.presentation.text_methods import MethodTexts
from agents_toolkit.presentation.text_sheets import SheetTexts
from agents_toolkit.presentation.text_subscriptions import SubscriptionTexts
from agents_toolkit.presentation.text_toolkit_history import ToolkitHistoryTexts
from agents_toolkit.presentation.text_versions import VersionTexts
from agents_toolkit.protocol.models import (
    Account,
    AccountError,
    AgentKind,
    HotkeyAction,
    Language,
    SeedItem,
    TileColor,
    TileMode,
)

# The name the main Claude account keeps until renamed; shown translated (Domain/Accounts/Account.cs: DefaultMainName).
_DEFAULT_MAIN_NAME = "Main"

# What a new subscription's form copies from the agent's main folder, by SeedItem.key, to the check box's text.
_SEED_KEYS = {
    "claude-settings": "ClaudeSeedSettings",
    "claude-instructions": "ClaudeSeedInstructions",
    "claude-rules": "ClaudeSeedRules",
    "claude-skills": "ClaudeSeedSkills",
    "claude-agents": "ClaudeSeedAgents",
    "claude-commands": "ClaudeSeedCommands",
    "claude-output-styles": "ClaudeSeedOutputStyles",
    "claude-mcp": "ClaudeSeedMcp",
    "codex-config": "CodexSeedConfig",
    "codex-instructions": "CodexSeedInstructions",
    "codex-skills": "CodexSeedSkills",
    "codex-prompts": "CodexSeedPrompts",
    "codex-rules": "CodexSeedRules",
    "agy-settings": "AgySeedSettings",
    "agy-mcp": "AgySeedMcp",
}


class FolderFormTexts(NamedTuple):
    """A new subscription's form with a folder: title, help, the risk ("" for none), the copy label (`{0}`: the
    master's name), "nothing to copy"."""

    title: str
    help: str
    warning: str
    copy_field: str
    nothing: str


class Texts(
    ConfigurationTexts,
    VersionTexts,
    MethodTexts,
    MachineTexts,
    FolderTexts,
    SubscriptionTexts,
    MemoryTexts,
    ToolkitHistoryTexts,
    SheetTexts,
):
    __slots__ = ()

    # The language's name in itself ("English", "Русский"), as language menus show it.
    language_name = Text("LanguageName")

    # Card and tray.
    app_title = Text("AppTitle")
    new_agent = Text("NewAgent")
    new_agent_in = Text("NewAgentIn")
    new_agent_opening = Text("NewAgentOpening")
    choose_folder = Text("ChooseFolder")
    default_folder_menu = Text("DefaultFolderMenu")
    last_used_folder = Text("LastUsedFolder")
    always_folder = Text("AlwaysFolder")

    # Settings.
    settings = Text("Settings")
    settings_menu = Text("SettingsMenu")
    settings_search = Text("SettingsSearch")
    settings_nothing_found = Text("SettingsNothingFound")
    settings_appearance = Text("SettingsAppearance")
    settings_system = Text("SettingsSystem")
    settings_launch = Text("SettingsLaunch")
    # The language select's label (with the colon an IDE's form puts after it).
    language_field = Text("LanguageField")

    # The settings window's footer (OK / Cancel / Apply) and its back / forward buttons (Back is shared).
    ok_button = Text("OkButton")
    apply_button = Text("ApplyButton")
    forward = Text("Forward")

    # The agents page: the agent type select and the subscriptions table.
    agent_field = Text("AgentField")
    subscriptions_field = Text("SubscriptionsField")
    column_default = Text("ColumnDefault")
    column_name = Text("ColumnName")
    column_plan = Text("ColumnPlan")
    nothing_to_show = Text("NothingToShow")

    # The keymap page: its folders, the toolbar's tips and the filter.
    shortcut_group_card = Text("ShortcutGroupCard")
    shortcut_group_agents = Text("ShortcutGroupAgents")
    expand_all = Text("ExpandAll")
    collapse_all = Text("CollapseAll")
    edit_shortcut = Text("EditShortcut")
    remove_shortcut = Text("RemoveShortcut")
    find_by_shortcut = Text("FindByShortcut")
    shortcut_filter = Text("ShortcutFilter")
    settings_agents = Text("SettingsAgents")
    settings_folders = Text("SettingsFolders")
    launch_folders_title = Text("LaunchFoldersTitle")
    launch_folders_help = Text("LaunchFoldersHelp")
    column_last_used = Text("ColumnLastUsed")
    cancel_launch = Text("CancelLaunch")
    settings_terminal = Text("SettingsTerminal")
    data_folder = Text("DataFolder")
    data_folder_help = Text("DataFolderHelp")
    open_button = Text("OpenButton")
    windows_terminal = Text("WindowsTerminal")
    terminal_help = Text("TerminalHelp")
    terminal_new_window = Text("TerminalNewWindow")
    terminal_new_tab = Text("TerminalNewTab")

    # Linux: the terminal emulator agents start in (empty = picked automatically).
    terminal_app_field = Text("TerminalAppField")
    terminal_app_help = Text("TerminalAppHelp")
    terminal_app_automatic = Text("TerminalAppAutomatic")
    subscriptions_help = Text("SubscriptionsHelp")
    add_claude_subscription = Text("AddClaudeSubscription")

    # A Claude subscription in a folder of its own (CLAUDE_CONFIG_DIR): its form and what to copy from the master.
    claude_add_title = Text("ClaudeAddTitle")
    claude_add_help = Text("ClaudeAddHelp")
    claude_copy_field = Text("ClaudeCopyField")
    claude_seed_settings = Text("ClaudeSeedSettings")
    claude_seed_instructions = Text("ClaudeSeedInstructions")
    claude_seed_rules = Text("ClaudeSeedRules")
    claude_seed_skills = Text("ClaudeSeedSkills")
    claude_seed_agents = Text("ClaudeSeedAgents")
    claude_seed_commands = Text("ClaudeSeedCommands")
    claude_seed_output_styles = Text("ClaudeSeedOutputStyles")
    claude_seed_mcp = Text("ClaudeSeedMcp")
    claude_seed_nothing = Text("ClaudeSeedNothing")

    # A subscription's browser profile (Settings › Subscriptions, the last step of Add subscription).
    browser_profile_field = Text("BrowserProfileField")
    browser_profile_none = Text("BrowserProfileNone")
    open_browser = Text("OpenBrowser")
    new_browser_profile = Text("NewBrowserProfile")
    browser_profile_help_claude = Text("BrowserProfileHelpClaude")
    browser_profile_help_codex = Text("BrowserProfileHelpCodex")
    browser_profile_help_antigravity = Text("BrowserProfileHelpAntigravity")
    no_browsers = Text("NoBrowsers")
    browser_profile_missing = Text("BrowserProfileMissing")
    browser_step_intro = Text("BrowserStepIntro")
    browser_step_done = Text("BrowserStepDone")

    # Each agent's master: the mark, the toolbar's buttons and the sync form under the table.
    master_badge = Text("MasterBadge")
    make_master = Text("MakeMaster")
    take_from_master = Text("TakeFromMaster")
    give_to_master = Text("GiveToMaster")
    sync_title_from = Text("SyncTitleFrom")
    sync_title_to = Text("SyncTitleTo")
    sync_help = Text("SyncHelp")
    sync_items_field = Text("SyncItemsField")
    sync_changes_field = Text("SyncChangesField")
    sync_nothing = Text("SyncNothing")
    sync_apply = Text("SyncApply")
    sync_added = Text("SyncAdded")
    sync_replaced = Text("SyncReplaced")
    sync_removed = Text("SyncRemoved")
    sync_done = Text("SyncDone")
    sync_done_no_backup = Text("SyncDoneNoBackup")

    # A Codex subscription: its form (name, what to copy from the main Codex folder) and its removal.
    add_codex_subscription = Text("AddCodexSubscription")
    codex_add_title = Text("CodexAddTitle")
    codex_add_help = Text("CodexAddHelp")
    codex_copy_field = Text("CodexCopyField")
    codex_seed_config = Text("CodexSeedConfig")
    codex_seed_instructions = Text("CodexSeedInstructions")
    codex_seed_skills = Text("CodexSeedSkills")
    codex_seed_prompts = Text("CodexSeedPrompts")
    codex_seed_rules = Text("CodexSeedRules")
    codex_seed_nothing = Text("CodexSeedNothing")
    codex_add_button = Text("CodexAddButton")

    # An Antigravity subscription's form: name, the risk, what to copy from the main folder.
    add_antigravity_subscription = Text("AddAntigravitySubscription")
    agy_add_title = Text("AgyAddTitle")
    agy_add_help = Text("AgyAddHelp")
    agy_add_warning = Text("AgyAddWarning")
    agy_copy_field = Text("AgyCopyField")
    agy_seed_settings = Text("AgySeedSettings")
    agy_seed_mcp = Text("AgySeedMcp")
    agy_seed_nothing = Text("AgySeedNothing")

    # Removing a subscription that has a folder (Codex, Antigravity): keep the folder or delete it.
    folder_remove_title = Text("FolderRemoveTitle")
    folder_keep = Text("FolderKeep")
    folder_delete = Text("FolderDelete")
    folder_not_deleted = Text("FolderNotDeleted")

    rename_account = Text("RenameAccount")
    save_button = Text("SaveButton")
    sign_in = Text("SignIn")
    signed_in = Text("SignedIn")
    not_signed_in = Text("NotSignedIn")
    hotkeys_title = Text("HotkeysTitle")
    hotkeys_help = Text("HotkeysHelp")
    hotkey_toggle_card = Text("HotkeyToggleCard")
    hotkey_history = Text("HotkeyHistory")
    hotkey_not_set = Text("HotkeyNotSet")
    hotkey_recording = Text("HotkeyRecording")
    hotkey_clear = Text("HotkeyClear")
    hotkey_taken = Text("HotkeyTaken")
    hotkey_needs_modifier = Text("HotkeyNeedsModifier")
    # "Already used for “{0}”": {0} is the other action.
    hotkey_used_for = Text("HotkeyUsedFor")

    subscriptions = Text("Subscriptions")
    add_subscription = Text("AddSubscription")
    main_account_name = Text("MainAccountName")
    default_badge = Text("DefaultBadge")
    remove_account = Text("RemoveAccount")
    five_hour_limit = Text("FiveHourLimit")
    weekly_limit = Text("WeeklyLimit")
    monthly_limit = Text("MonthlyLimit")
    resets_in = Text("ResetsIn")
    window_reset = Text("WindowReset")
    no_usage_yet = Text("NoUsageYet")
    no_agy_data_yet = Text("NoAgyDataYet")
    updated_ago = Text("UpdatedAgo")
    active_sessions = Text("ActiveSessions")
    no_sessions = Text("NoSessions")
    no_sessions_short = Text("NoSessionsShort")
    working = Text("Working")
    tray_waiting_one = Text("TrayWaitingOne")
    tray_waiting_few = Text("TrayWaitingFew")
    tray_waiting_many = Text("TrayWaitingMany")
    tray_finished_one = Text("TrayFinishedOne")
    tray_finished_few = Text("TrayFinishedFew")
    tray_finished_many = Text("TrayFinishedMany")
    idle = Text("Idle")
    waiting = Text("Waiting")
    running = Text("Running")
    tokens_of = Text("TokensOf")
    no_context = Text("NoContext")
    recent_sessions = Text("RecentSessions")
    resume = Text("Resume")
    ago = Text("Ago")
    go_to_window = Text("GoToWindow")
    open_folder = Text("OpenFolder")
    detached = Text("Detached")
    headless = Text("Headless")
    # A server's session row: how the files of its folder's mapping stand (none while in step or syncing).
    files_paused = Text("FilesPaused")
    files_problem = Text("FilesProblem")
    files_conflicts = Text("FilesConflicts")
    files_preparing = Text("FilesPreparing")
    files_first_pass = Text("FilesFirstPass")
    files_stopped = Text("FilesStopped")
    stop_session = Text("StopSession")
    stop_title = Text("StopTitle")
    stop_text = Text("StopText")
    cancel = Text("Cancel")
    read_error = Text("ReadError")
    launch_error = Text("LaunchError")
    action_error = Text("ActionError")
    window_not_found = Text("WindowNotFound")
    agent_not_found = Text("AgentNotFound")
    # A launch on a server whose folder could not be mapped there: {0} is the refusal's raw detail.
    folder_map_refused = Text("FolderMapRefused")

    # macOS: osascript could not open Terminal (the Automation permission was refused, or its question timed out).
    terminal_not_allowed = Text("TerminalNotAllowed")
    terminal_not_allowed_text = Text("TerminalNotAllowedText")
    terminal_no_answer = Text("TerminalNoAnswer")
    terminal_no_answer_text = Text("TerminalNoAnswerText")
    back = Text("Back")
    search_sessions = Text("SearchSessions")
    # The Recent section's header button: the session history.
    history_button = Text("HistoryButton")

    # The history's pages, pinned and hidden project folders (its tab menu, the settings page), pinned sessions.
    settings_history = Text("SettingsHistory")
    history_folders_title = Text("HistoryFoldersTitle")
    history_folders_help = Text("HistoryFoldersHelp")
    column_pinned = Text("ColumnPinned")
    column_folder = Text("ColumnFolder")
    add_history_folder = Text("AddHistoryFolder")
    search_words_history = Text("SearchWordsHistory")
    pin_tab = Text("PinTab")
    unpin_tab = Text("UnpinTab")
    hide_folder = Text("HideFolder")
    search_folders = Text("SearchFolders")
    no_folder_matches = Text("NoFolderMatches")
    history_settings_menu = Text("HistorySettingsMenu")
    pin_session = Text("PinSession")
    unpin_session = Text("UnpinSession")
    search_range = Text("SearchRange")

    # Session rows' tooltips.
    tooltip_context = Text("TooltipContext")
    tooltip_model = Text("TooltipModel")
    tooltip_started = Text("TooltipStarted")
    tooltip_last_active = Text("TooltipLastActive")
    tooltip_prompts = Text("TooltipPrompts")
    previous_page = Text("PreviousPage")
    next_page = Text("NextPage")
    # The placeholder of the search over the subscription list (more than sixteen subscriptions, or chosen).
    search_subscriptions = Text("SearchSubscriptions")

    # The view menu under "+": the subscriptions as tiles, icons or a list.
    subscription_view_menu = Text("SubscriptionViewMenu")
    view_tiles = Text("ViewTiles")
    view_icons = Text("ViewIcons")
    view_list = Text("ViewList")

    # Tiles: hidden ones, backgrounds; the tile's menu, the view menu's extras and the settings' tiles page.
    hide_tile = Text("HideTile")
    tile_background_menu = Text("TileBackgroundMenu")
    tile_settings_menu = Text("TileSettingsMenu")
    show_hidden_tiles = Text("ShowHiddenTiles")
    all_tiles_hidden = Text("AllTilesHidden")
    settings_tiles = Text("SettingsTiles")
    tile_view_field = Text("TileViewField")
    tile_view_title = Text("TileViewTitle")
    view_auto = Text("ViewAuto")
    view_auto_detail = Text("ViewAutoDetail")
    tiles_title = Text("TilesTitle")
    tiles_help = Text("TilesHelp")
    column_shown = Text("ColumnShown")
    column_agent = Text("ColumnAgent")
    column_background = Text("ColumnBackground")
    show_all_tiles = Text("ShowAllTiles")
    tile_background_field = Text("TileBackgroundField")
    search_words_tile_view = Text("SearchWordsTileView")
    search_words_tiles = Text("SearchWordsTiles")
    tile_color_none = Text("TileColorNone")
    tile_color_red = Text("TileColorRed")
    tile_color_orange = Text("TileColorOrange")
    tile_color_yellow = Text("TileColorYellow")
    tile_color_green = Text("TileColorGreen")
    tile_color_teal = Text("TileColorTeal")
    tile_color_blue = Text("TileColorBlue")
    tile_color_purple = Text("TileColorPurple")
    tile_color_pink = Text("TileColorPink")
    tile_color_gray = Text("TileColorGray")

    search_placeholder = Text("SearchPlaceholder")
    search_all = Text("SearchAll")
    search_loading = Text("SearchLoading")
    search_no_matches = Text("SearchNoMatches")
    language_menu = Text("LanguageMenu")
    open_data_folder = Text("OpenDataFolder")
    # The tray menu's first entry where a click on the icon opens the menu (GNOME).
    open_card = Text("OpenCard")
    exit = Text("Exit")

    # Add-subscription dialog.
    add_name = Text("AddName")
    remove_title = Text("RemoveTitle")
    remove_text = Text("RemoveText")

    # Validation.
    err_name_required = Text("ErrNameRequired")
    err_name_too_long = Text("ErrNameTooLong")
    err_name_taken = Text("ErrNameTaken")
    err_not_found = Text("ErrNotFound")
    err_main_immutable = Text("ErrMainImmutable")

    # Plural forms: one / few / many (Russian; English uses one and many).
    sessions_one = Text("SessionsOne")
    sessions_few = Text("SessionsFew")
    sessions_many = Text("SessionsMany")
    working_one = Text("WorkingOne")
    working_few = Text("WorkingFew")
    working_many = Text("WorkingMany")
    idle_one = Text("IdleOne")
    idle_few = Text("IdleFew")
    idle_many = Text("IdleMany")

    # Durations: {0} is the number.
    duration_days = Text("DurationDays")
    duration_hours = Text("DurationHours")
    duration_minutes = Text("DurationMinutes")
    duration_under_minute = Text("DurationUnderMinute")

    # Words that find a settings page in the search besides its labels (SettingsSearch).
    search_words_appearance = Text("SearchWordsAppearance")
    search_words_system = Text("SearchWordsSystem")
    search_words_language = Text("SearchWordsLanguage")
    search_words_data_folder = Text("SearchWordsDataFolder")
    search_words_agents = Text("SearchWordsAgents")
    search_words_launch = Text("SearchWordsLaunch")
    search_words_folders = Text("SearchWordsFolders")
    search_words_terminal = Text("SearchWordsTerminal")
    search_words_terminal_app = Text("SearchWordsTerminalApp")
    search_words_shortcuts = Text("SearchWordsShortcuts")

    def search_range_text(self, first: int, last: int, total: int) -> str:
        """ "31–60 of 245": the results of the page shown, 1-based, and every match."""
        return self.format_with(self.search_range, first, last, total)

    def view_name(self, view: TileMode) -> str:
        match view:
            case TileMode.TWO_ROWS:
                return self.view_icons
            case TileMode.LIST:
                return self.view_list
            case _:
                return self.view_tiles

    def show_hidden_tiles_count(self, count: int) -> str:
        """ "Show hidden tiles (2)": the view menu under "+", while some are hidden."""
        return self.format_with(self.show_hidden_tiles, count)

    def automatic_terminal(self, terminal: str) -> str:
        """The empty terminal field's hint on Linux: "Automatic: kitty"."""
        return self.format_with(self.terminal_app_automatic, terminal)

    def tile_background_for(self, name: str) -> str:
        """The label over the colours of the selected row on the tiles page: "Background of “Work”:"."""
        return self.format_with(self.tile_background_field, name)

    def tile_color_name(self, color: TileColor) -> str:
        names = {
            TileColor.RED: self.tile_color_red,
            TileColor.ORANGE: self.tile_color_orange,
            TileColor.YELLOW: self.tile_color_yellow,
            TileColor.GREEN: self.tile_color_green,
            TileColor.TEAL: self.tile_color_teal,
            TileColor.BLUE: self.tile_color_blue,
            TileColor.PURPLE: self.tile_color_purple,
            TileColor.PINK: self.tile_color_pink,
            TileColor.GRAY: self.tile_color_gray,
        }
        return names.get(color, self.tile_color_none)

    def session_count(self, n: int) -> str:
        return self._counted(n, self.sessions_one, self.sessions_few, self.sessions_many)

    def tooltip(self, sessions: int, working: int, waiting: int = 0, finished: int = 0) -> str:
        """The tray icon's tooltip: "Agents · 3 sessions · 1 working · 1 waiting for you · 1 finished"."""
        if sessions == 0:
            return f"{self.app_title} · {self.no_sessions_short}"
        parts = [self.app_title, self.session_count(sessions)]
        if working > 0:
            parts.append(f"{working} {self.working}")
        if waiting > 0:
            parts.append(self._counted(waiting, self.tray_waiting_one, self.tray_waiting_few, self.tray_waiting_many))
        if finished > 0:
            parts.append(
                self._counted(finished, self.tray_finished_one, self.tray_finished_few, self.tray_finished_many)
            )
        return " · ".join(parts)

    def session_summary(self, working: int, idle: int) -> str:
        """The card's title strip: "2 working · 1 idle", each part only when there are such sessions."""
        parts: list[str] = []
        if working > 0:
            parts.append(self._counted(working, self.working_one, self.working_few, self.working_many))
        if idle > 0:
            parts.append(self._counted(idle, self.idle_one, self.idle_few, self.idle_many))
        return " · ".join(parts)

    def hotkey_action_name(self, action: HotkeyAction) -> str:
        match action:
            case HotkeyAction.TOGGLE_CARD:
                return self.hotkey_toggle_card
            case HotkeyAction.NEW_AGENT:
                return self.new_agent
            case _:
                return self.hotkey_history

    def error_text(self, error: AccountError) -> str:
        texts = {
            AccountError.NAME_REQUIRED: self.err_name_required,
            AccountError.NAME_TOO_LONG: self.err_name_too_long,
            AccountError.NAME_TAKEN: self.err_name_taken,
            AccountError.NOT_FOUND: self.err_not_found,
            AccountError.MAIN_IMMUTABLE: self.err_main_immutable,
        }
        return texts.get(error, self.action_error)

    def account_name(self, account: Account) -> str:
        return self.main_account_name if account.is_main and account.name == _DEFAULT_MAIN_NAME else account.name

    def seed_name(self, item: SeedItem) -> str:
        """A check box of a new subscription's form: what is copied from the agent's main folder."""
        key = _SEED_KEYS.get(item.key)
        return item.relative_path if key is None else self.text(key)

    def folder_form(self, agent: AgentKind) -> FolderFormTexts:
        """The texts of the form for a new subscription with a folder."""
        if agent == AgentKind.CLAUDE:
            return FolderFormTexts(
                self.claude_add_title, self.claude_add_help, "", self.claude_copy_field, self.claude_seed_nothing
            )
        if agent == AgentKind.ANTIGRAVITY:
            return FolderFormTexts(
                self.agy_add_title, self.agy_add_help, self.agy_add_warning, self.agy_copy_field, self.agy_seed_nothing
            )
        return FolderFormTexts(
            self.codex_add_title, self.codex_add_help, "", self.codex_copy_field, self.codex_seed_nothing
        )

    def _counted(self, n: int, one: str, few: str, many: str) -> str:
        """ "3 sessions": the number and the word's form for it."""
        return f"{n} {plural.pick(self.language, n, one, few, many)}"


class LanguageConfig(Protocol):
    """The settings' language (C#: AppConfig.Language); `AppConfig` fits."""

    @property
    def language(self) -> Language: ...


class StateWithConfig(Protocol):
    """What `state_texts` reads of the backend's state mirror (C#: IBackendState)."""

    @property
    def config(self) -> LanguageConfig: ...


_ENGLISH = Texts(Language.EN, ENGLISH_STRINGS)
_RUSSIAN = Texts(Language.RU, RUSSIAN_STRINGS)


def texts_for(language: Language) -> Texts:
    """The texts of `language` (C#: Texts.For); English for any language without its own."""
    return _RUSSIAN if language == Language.RU else _ENGLISH


def state_texts(state: StateWithConfig) -> Texts:
    """The texts in the language the backend's settings choose (C#: `state.Texts`, SettingsTexts.cs)."""
    return texts_for(state.config.language)
