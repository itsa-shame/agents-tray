"""Settings changed in the settings window and not saved yet, like an IDE's, and the choices the window offers
(Domain/Config/Draft/SettingsDraft.cs, FolderChoices.cs, TerminalAppChoice.cs).

Apply and OK save the whole draft at once; Cancel and closing the window drop it. A None field is unchanged; a value
equal to the saved one counts as unchanged (`against`). `tiles` holds only the tiles whose look was changed, so a
change made meanwhile from the card (hiding a tile) is not undone by saving the draft.

One deliberate difference: C# compares a drafted `launch` with the saved one by reference (LaunchConfigs has no `==`),
so a launch list edited back to the saved one stays in its draft; here it compares by value and leaves the draft, as
the type's own rule says ("a value equal to the saved one counts as unchanged").
"""

from __future__ import annotations

import dataclasses
from collections.abc import Sequence

from agents_toolkit.domain import (
    agent_tokens,
    browsers,
    hidden_folders,
    history,
    launch_methods,
    telemetry,
    tile_looks,
    version_choices,
)
from agents_toolkit.domain.config import default_folder
from agents_toolkit.domain.text import cut, distinct_ignore_case, equals_ignore_case, trim
from agents_toolkit.protocol.models import AppConfig, SettingsDraft, TerminalAppChoice, TileLook

NONE = SettingsDraft()

TERMINAL_APP_MAX_LENGTH = 260
"""TerminalAppChoice.MaxLength."""


# SettingsDraft


def is_empty(draft: SettingsDraft) -> bool:
    return draft == NONE


def against(draft: SettingsDraft, config: AppConfig, saved_default: str | None) -> SettingsDraft:
    """The draft without what equals the saved settings; `saved_default` is the default tile's id."""
    kept_tiles = (
        tile_looks.where(draft.tiles, lambda key, look: tile_looks.look_for(config.tiles, key) != look)
        if draft.tiles is not None
        else None
    )
    return SettingsDraft(
        language=None if draft.language == config.language else draft.language,
        default=None if draft.default is not None and draft.default.id == saved_default else draft.default,
        folder=None if draft.folder is not None and draft.folder.folder == config.pinned_folder else draft.folder,
        terminal=None if draft.terminal == config.terminal else draft.terminal,
        hotkeys=None if draft.hotkeys == config.hotkeys else draft.hotkeys,
        view=None if draft.view is not None and draft.view.mode == config.subscription_view else draft.view,
        tiles=kept_tiles if kept_tiles else None,
        history=None if draft.history is not None and history.equals(draft.history, config.history) else draft.history,
        versions=version_choices.against(draft.versions, config.versions) if draft.versions is not None else None,
        launch=None if draft.launch is not None and dict(draft.launch) == dict(config.launch_configs) else draft.launch,
        terminal_app=None
        if draft.terminal_app is not None and draft.terminal_app.app == config.terminal_app
        else draft.terminal_app,
        methods=None
        if draft.methods is not None and launch_methods.equals(draft.methods, config.launch_methods)
        else draft.methods,
        stop=None if draft.stop == config.stop_action else draft.stop,
        agent_tokens=None
        if draft.agent_tokens is not None and agent_tokens.equals(draft.agent_tokens, config.agent_tokens)
        else draft.agent_tokens,
        hidden=None
        if draft.hidden is not None and hidden_folders.equals(draft.hidden, config.hidden_folders)
        else draft.hidden,
        telemetry=None
        if draft.telemetry is not None and telemetry.equals(draft.telemetry, config.telemetry)
        else draft.telemetry,
        browsers=None
        if draft.browsers is not None and browsers.equals(draft.browsers, config.browsers)
        else draft.browsers,
    )


def apply_to(draft: SettingsDraft, config: AppConfig) -> AppConfig:
    """The config as saving the draft makes it (a Claude default subscription also changes the subscriptions, which
    the backend does)."""
    return dataclasses.replace(
        config,
        language=draft.language if draft.language is not None else config.language,
        default_agent=draft.default.agent if draft.default is not None else config.default_agent,
        pinned_folder=draft.folder.folder if draft.folder is not None else config.pinned_folder,
        terminal=draft.terminal if draft.terminal is not None else config.terminal,
        hotkeys=draft.hotkeys if draft.hotkeys is not None else config.hotkeys,
        subscription_view=draft.view.mode if draft.view is not None else config.subscription_view,
        tiles=tile_looks.merge(config.tiles, draft.tiles) if draft.tiles is not None else config.tiles,
        history=draft.history if draft.history is not None else config.history,
        versions=version_choices.apply_to(draft.versions, config.versions)
        if draft.versions is not None
        else config.versions,
        launch_configs=draft.launch if draft.launch is not None else config.launch_configs,
        terminal_app=draft.terminal_app.app if draft.terminal_app is not None else config.terminal_app,
        launch_methods=draft.methods if draft.methods is not None else config.launch_methods,
        stop_action=draft.stop if draft.stop is not None else config.stop_action,
        agent_tokens=draft.agent_tokens if draft.agent_tokens is not None else config.agent_tokens,
        hidden_folders=draft.hidden if draft.hidden is not None else config.hidden_folders,
        telemetry=draft.telemetry if draft.telemetry is not None else config.telemetry,
        browsers=draft.browsers if draft.browsers is not None else config.browsers,
    )


def look_of(draft: SettingsDraft, config: AppConfig, account_id: str) -> TileLook:
    """A tile's look as the settings show it: the drafted one, else the saved one."""
    drafted = tile_looks.find(draft.tiles, account_id) if draft.tiles is not None else None
    return drafted if drafted is not None else tile_looks.look_for(config.tiles, account_id)


# TerminalAppChoice


def terminal_app_choice(text: str | None) -> TerminalAppChoice:
    """TerminalAppChoice.From: the text as typed: trimmed, empty as automatic, longer than TERMINAL_APP_MAX_LENGTH
    cut."""
    value = trim(text) if text is not None else ""
    return TerminalAppChoice(app=cut(value, TERMINAL_APP_MAX_LENGTH) if value else None)


# FolderChoices: the folders the "New agent in..." menu offers. Folders compare without case; each is listed once,
# first seen first.


def start_in(config: AppConfig, recent_folders: Sequence[str]) -> tuple[str, ...]:
    """Start here: the default folder (pinned, last or home) first, then the last folder and the recent ones, the
    hidden ones left out (the default folder never is)."""
    shown = _distinct([default_folder(config), config.last_folder, *recent_folders])
    return _visible(shown, config, default_folder(config))


def to_pin(config: AppConfig, recent_folders: Sequence[str]) -> tuple[str, ...]:
    """Pin one of these: the pinned folder, the last folder and the recent ones (home only when it was used), the
    hidden ones left out (the pinned folder never is)."""
    return _visible(
        _distinct([config.pinned_folder, config.last_folder, *recent_folders]), config, config.pinned_folder
    )


def known(config: AppConfig, recent_folders: Sequence[str]) -> tuple[str, ...]:
    """Every folder "New agent in" knows, the hidden ones too (Settings › Launch › Folders): the default folder first,
    the last and the recent ones, then the hidden ones not among them."""
    return _distinct([default_folder(config), config.last_folder, *recent_folders, *config.hidden_folders])


def _visible(folders: tuple[str, ...], config: AppConfig, kept: str | None) -> tuple[str, ...]:
    return tuple(
        folder
        for folder in folders
        if same_folder(folder, kept) or not hidden_folders.contains(config.hidden_folders, folder)
    )


def same_folder(first: str | None, second: str | None) -> bool:
    """FolderChoices.Same: both given and equal, case aside."""
    return first is not None and second is not None and equals_ignore_case(first, second)


def _distinct(folders: Sequence[str | None]) -> tuple[str, ...]:
    return tuple(distinct_ignore_case([folder for folder in folders if folder is not None]))
