"""The keyboard shortcuts page as an IDE's keymap (UI/Components/Settings/ViewModels/SettingsViewModel.Hotkeys.cs).

A toolbar (expand all, collapse all, record the selected action's shortcut, remove it; a filter and "find by shortcut"
on the right), the actions in folders. A click selects an action, a double click or ✎ records its next key combination
(the shell keeps it from other apps meanwhile) into the draft; a chord without Ctrl, Alt or Win, or one another action
has, is refused with a reason; a saved one another app holds is marked (known after Apply registers it). The page is
in the tree only where the platform has global shortcuts (not on Linux), but its state is kept everywhere.
"""

from __future__ import annotations

import logging
from collections.abc import Mapping, Sequence
from types import MappingProxyType

from agents_toolkit.domain import hotkeys as hotkey_rules
from agents_toolkit.domain.hotkeys import HotkeyProblem
from agents_toolkit.domain.text import trim
from agents_toolkit.presentation.settings import settings_keys as keys
from agents_toolkit.presentation.settings import shortcut_tree
from agents_toolkit.presentation.settings.models import ShortcutGroup
from agents_toolkit.presentation.settings.rows import ShortcutRow
from agents_toolkit.presentation.settings.vm_base import SettingsBase
from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.protocol.models import Hotkey, HotkeyAction, Hotkeys

_log = logging.getLogger(__name__)

NO_PROBLEMS: Mapping[HotkeyAction, str] = MappingProxyType({})


class HotkeysPart(SettingsBase):
    _closed_shortcut_groups: frozenset[ShortcutGroup]
    _found_shortcut: Hotkey | None
    _problems: Mapping[HotkeyAction, str]
    _recording: HotkeyAction | None
    _selected_shortcut: HotkeyAction | None
    _shortcut_filter: str
    _shortcut_rows: tuple[ShortcutRow, ...]
    _taken: tuple[HotkeyAction, ...]
    _is_finding_shortcut: bool

    def _init_hotkeys(self) -> None:
        self._closed_shortcut_groups = frozenset()
        self._found_shortcut = None
        self._problems = NO_PROBLEMS
        self._recording = None
        self._selected_shortcut = None
        self._shortcut_filter = ""
        self._shortcut_rows = ()
        self._taken = ()
        self._is_finding_shortcut = False

    @property
    def shortcut_rows(self) -> tuple[ShortcutRow, ...]:
        return self._shortcut_rows

    @property
    def has_no_shortcut_rows(self) -> bool:
        return len(self._shortcut_rows) == 0

    @property
    def shortcut_filter(self) -> str:
        """The filter above the tree: typing drops a shortcut found by its keys."""
        return self._shortcut_filter

    @shortcut_filter.setter
    def shortcut_filter(self, value: str) -> None:
        if self._set("shortcut_filter", value):
            self._found_shortcut = None
            self._update_hotkeys()

    @property
    def is_finding_shortcut(self) -> bool:
        """ "Find by shortcut" is waiting for keys (its button is accent meanwhile)."""
        return self._is_finding_shortcut

    @property
    def can_edit_shortcut(self) -> bool:
        return self._selected_shortcut is not None

    @property
    def can_remove_shortcut(self) -> bool:
        action = self._selected_shortcut
        return action is not None and hotkey_rules.hotkey_for(self._shown_hotkeys, action) is not None

    def set_taken(self, taken: Sequence[HotkeyAction]) -> None:
        """The actions whose shortcut another app holds (the last registration's answer)."""
        self._taken = tuple(taken)
        self._update_hotkeys()

    def expand_all_shortcuts(self) -> None:
        self._set_all_shortcut_groups(True)

    def collapse_all_shortcuts(self) -> None:
        self._set_all_shortcut_groups(False)

    def edit_shortcut(self) -> None:
        """✎: records the selected action's shortcut."""
        if self._selected_shortcut is not None:
            self.record(self._selected_shortcut)

    def record(self, action: HotkeyAction) -> None:
        """A double click on an action: records its shortcut; recording the action being recorded again cancels it."""
        start(self._record_async(action), _log, "recording a shortcut")

    def find_shortcut(self) -> None:
        """ "Find by shortcut": the next key combination filters the tree to the actions that have exactly it."""
        start(self._find_shortcut_async(), _log, "finding a shortcut")

    def remove_shortcut(self) -> None:
        action = self._selected_shortcut
        if action is None:
            return
        self._stop_recording()
        self._problems = self._without_problem(action)
        shown = self._shown_hotkeys
        self._change(self._with_draft(hotkeys=hotkey_rules.with_hotkey(shown, action, None)))

    def toggle_shortcut_group(self, group: ShortcutGroup) -> None:
        closed = self._closed_shortcut_groups
        self._closed_shortcut_groups = closed - {group} if group in closed else closed | {group}
        self._update_hotkeys()

    def select_shortcut(self, action: HotkeyAction) -> None:
        self._selected_shortcut = action
        self._update_hotkeys()

    def _stop_recording(self) -> None:
        """A recording (an action's or "find by shortcut") in progress stops."""
        if self._recording is not None or self._is_finding_shortcut:
            self._actions.cancel_hotkey_recording()
            self._recording = None
            self._is_finding_shortcut = False

    async def _record_async(self, action: HotkeyAction) -> None:
        again = self._recording == action
        self._stop_recording()
        if again:
            self._update_hotkeys()
            return
        self._recording = action
        self._selected_shortcut = action
        self._problems = self._without_problem(action)
        self._update_hotkeys()
        chord = await self._actions.record_hotkey()
        if self._recording != action:
            return
        self._recording = None
        if chord is not None:
            shown = self._shown_hotkeys
            check = hotkey_rules.check(shown, action, chord)
            if check.problem == HotkeyProblem.NONE:
                self._change(self._with_draft(hotkeys=hotkey_rules.with_hotkey(shown, action, check.hotkey)))
            elif check.problem == HotkeyProblem.USED_ELSEWHERE and check.other is not None:
                used = self._t.format_with(self._t.hotkey_used_for, self._t.hotkey_action_name(check.other))
                self._problems = self._with_problem(action, used)
            else:
                self._problems = self._with_problem(action, self._t.hotkey_needs_modifier)
        self._update_hotkeys()

    async def _find_shortcut_async(self) -> None:
        again = self._is_finding_shortcut
        self._stop_recording()
        if again:
            self._update_hotkeys()
            return
        self._is_finding_shortcut = True
        self._update_hotkeys()
        chord = await self._actions.record_hotkey()
        if not self._is_finding_shortcut:
            return
        self._is_finding_shortcut = False
        shortcut = hotkey_rules.from_chord(chord) if chord is not None else None
        if shortcut is not None:
            # Shown in the filter box without counting as typing, which would drop it again.
            self._shortcut_filter = hotkey_rules.text(shortcut)
            self._found_shortcut = shortcut
            self.changed("shortcut_filter")
        self._update_hotkeys()

    def _set_all_shortcut_groups(self, open_all: bool) -> None:
        self._closed_shortcut_groups = frozenset() if open_all else frozenset(shortcut_tree.GROUPS)
        self._update_hotkeys()

    def _update_hotkeys(self) -> None:
        """Rebuilds the tree: the folders with an action the filter keeps (all open while filtering), then their
        actions."""
        shown = self._shown_hotkeys
        saved = self._config.hotkeys if self._config is not None else hotkey_rules.NONE
        found = self._found_shortcut
        kept = set(
            shortcut_tree.filter_by_shortcut(shown, found)
            if found is not None
            else shortcut_tree.filter_actions(shown, self._shortcut_filter)
        )
        filtering = found is not None or trim(self._shortcut_filter) != ""
        rows: list[ShortcutRow] = []
        for group in shortcut_tree.GROUPS:
            actions = [action for action in shortcut_tree.actions_of(group) if action in kept]
            if not actions:
                continue
            is_open = filtering or group not in self._closed_shortcut_groups
            rows.append(self._group_row(group, is_open))
            if is_open:
                rows.extend(self._action_row(group, action, shown, saved) for action in actions)
        # The toolbar acts on the selected action only while it can be seen.
        if self._selected_shortcut is not None and all(row.action != self._selected_shortcut for row in rows):
            self._selected_shortcut = None
        self._set("shortcut_rows", tuple(rows))
        self.changed("has_no_shortcut_rows", "is_finding_shortcut", "can_edit_shortcut", "can_remove_shortcut")

    def _group_row(self, group: ShortcutGroup, is_open: bool) -> ShortcutRow:
        return ShortcutRow(
            group=group,
            action=None,
            title=shortcut_tree.group_name(self._t, group),
            keys="",
            is_set=False,
            is_recording=False,
            problem=None,
            is_match=False,
            is_selected=False,
            is_expanded=is_open,
        )

    def _action_row(self, group: ShortcutGroup, action: HotkeyAction, shown: Hotkeys, saved: Hotkeys) -> ShortcutRow:
        t = self._t
        hotkey = hotkey_rules.hotkey_for(shown, action)
        recording = self._recording == action
        # "Taken" is the registration's answer for the saved shortcut; a drafted one is not registered yet.
        taken = hotkey is not None and hotkey == hotkey_rules.hotkey_for(saved, action) and action in self._taken
        problem = self._problems.get(action)
        if problem is None and taken:
            problem = t.hotkey_taken
        if recording:
            shown_keys = t.hotkey_recording
        else:
            shown_keys = hotkey_rules.text(hotkey) if hotkey is not None else t.hotkey_not_set
        return ShortcutRow(
            group=group,
            action=action,
            title=t.hotkey_action_name(action),
            keys=shown_keys,
            is_set=hotkey is not None,
            is_recording=recording,
            problem=problem,
            is_match=keys.shortcut(action) in self._match.keys
            or shortcut_tree.name_matches(action, self._shortcut_filter),
            is_selected=self._selected_shortcut == action,
            is_expanded=True,
        )

    def _with_problem(self, action: HotkeyAction, problem: str) -> Mapping[HotkeyAction, str]:
        return {**self._problems, action: problem}

    def _without_problem(self, action: HotkeyAction) -> Mapping[HotkeyAction, str]:
        return {key: value for key, value in self._problems.items() if key != action}
