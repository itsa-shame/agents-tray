"""The settings' forms, kept across refreshes so typing never rebuilds them
(UI/Components/Settings/ViewModels/Editors/RenameEditor.cs, AddSubscriptionEditor.cs, AddFolderEditor.cs,
SeedChoice.cs; the sync with the master is in sync_editor.py, the configuration's row editors in row_editors.py).

Each is a view model of its own: the view binds its controls to the properties (watching `changed` names equal to
them) and calls the methods. C#'s commands are the methods; a command's CanExecute is a `can_*` property.
"""

from __future__ import annotations

import logging
from collections.abc import Callable, Coroutine
from typing import Any

from agents_tray.presentation.settings.vm_support import NotifyingModel, start
from agents_tray.presentation.texts import FolderFormTexts, Texts
from agents_tray.protocol.models import AgentKind, SeedItem

_log = logging.getLogger(__name__)

type Confirm = Callable[[], Coroutine[Any, Any, None]]

_NO_FOLDER_TEXTS = FolderFormTexts("", "", "", "", "")


class RenameEditor(NotifyingModel):
    """The rename in progress: the edited row's text box binds to it through its row, so typing never rebuilds the
    table. The settings run its methods (save: Enter or ✓, cancel: Esc or ×)."""

    def __init__(self, save: Callable[[], None], cancel: Callable[[], None]) -> None:
        super().__init__()
        self._save = save
        self._cancel = cancel
        self._name = ""
        self._error: str | None = None

    @property
    def name(self) -> str:
        return self._name

    @name.setter
    def name(self, value: str) -> None:
        self._set("name", value)

    @property
    def error(self) -> str | None:
        return self._error

    @error.setter
    def error(self, value: str | None) -> None:
        if self._set("error", value):
            self.changed("has_error")

    @property
    def has_error(self) -> bool:
        return self._error is not None

    def save(self) -> None:
        self._save()

    def cancel(self) -> None:
        self._cancel()


class AddSubscriptionEditor(NotifyingModel):
    """A new Claude subscription's form, under the Claude table: name and setup token, as in the card."""

    def __init__(self, confirm: Confirm, cancel: Callable[[], None], get_token: Callable[[], None]) -> None:
        super().__init__()
        self._confirm = confirm
        self._cancel = cancel
        self._get_token = get_token
        self._name = ""
        self._token = ""
        self._error: str | None = None
        self._busy = False

    @property
    def name(self) -> str:
        return self._name

    @name.setter
    def name(self, value: str) -> None:
        self._set("name", value)

    @property
    def token(self) -> str:
        """The token being typed; cleared whenever the form closes or the subscription was added."""
        return self._token

    @token.setter
    def token(self, value: str) -> None:
        self._set("token", value)

    @property
    def error(self) -> str | None:
        return self._error

    @error.setter
    def error(self, value: str | None) -> None:
        if self._set("error", value):
            self.changed("has_error")

    @property
    def has_error(self) -> bool:
        return self._error is not None

    @property
    def busy(self) -> bool:
        return self._busy

    @busy.setter
    def busy(self, value: bool) -> None:
        if self._set("busy", value):
            self.changed("can_confirm")

    @property
    def can_confirm(self) -> bool:
        """The Add button is enabled: no add in progress (C#: ConfirmCommand.CanExecute)."""
        return not self._busy

    def confirm(self) -> None:
        if self.can_confirm:
            start(self._confirm(), _log, "adding a Claude subscription")

    def cancel(self) -> None:
        self._cancel()

    def get_token(self) -> None:
        self._get_token()

    def reset(self) -> None:
        self.name = ""
        self.token = ""
        self.error = None


def ticked_at_first(item: SeedItem) -> bool:
    """SeedChoice.TickedAtFirst: skills and rules, and Antigravity's two files; settings, instructions and the rest
    are the person's choice."""
    return item.key.endswith(("-skills", "-rules")) or item.key.startswith("agy-")


class SeedChoice(NotifyingModel):
    """One check box of a new subscription's form or of the sync with the master: an item of the agent's folder
    (skills and rules ticked at first). `toggled`: called after a tick changes (the sync filters its changes)."""

    def __init__(self, item: SeedItem, text: str, toggled: Callable[[], None] | None = None) -> None:
        super().__init__()
        self._item = item
        self._text = text
        self._is_checked = ticked_at_first(item)
        self._toggled = toggled

    @property
    def item(self) -> SeedItem:
        return self._item

    @property
    def text(self) -> str:
        return self._text

    @property
    def is_checked(self) -> bool:
        return self._is_checked

    @is_checked.setter
    def is_checked(self, value: bool) -> None:
        self._set("is_checked", value)

    def toggle(self) -> None:
        self.is_checked = not self._is_checked
        if self._toggled is not None:
            self._toggled()


class AddFolderEditor(NotifyingModel):
    """A new subscription's form with a folder, under the agent's table: its name, what its folder starts with
    (copied from the agent's master; only the items it has are offered), and the agent's texts: title, help and, for
    Antigravity, the risk to the account. Claude's leads to its setup-token form (`use_token`)."""

    def __init__(self, confirm: Confirm, cancel: Callable[[], None], use_token: Callable[[], None]) -> None:
        super().__init__()
        self._confirm = confirm
        self._cancel = cancel
        self._use_token = use_token
        self._agent = AgentKind.CODEX
        self._master = ""
        self._texts = _NO_FOLDER_TEXTS
        self._name = ""
        self._choices: tuple[SeedChoice, ...] = ()
        self._error: str | None = None
        self._busy = False

    @property
    def agent(self) -> AgentKind:
        """The agent the form adds a subscription for."""
        return self._agent

    @property
    def title(self) -> str:
        return self._texts.title

    @property
    def help(self) -> str:
        return self._texts.help

    @property
    def warning(self) -> str:
        """The risk of adding one (Antigravity); empty for none."""
        return self._texts.warning

    @property
    def has_warning(self) -> bool:
        return len(self.warning) > 0

    @property
    def can_use_token(self) -> bool:
        """Claude: the way to a setup-token subscription instead of a folder."""
        return self._agent == AgentKind.CLAUDE

    def use_token(self) -> None:
        if self.can_use_token:
            self._use_token()

    @property
    def copy_field(self) -> str:
        return self._texts.copy_field

    @property
    def nothing_text(self) -> str:
        return self._texts.nothing

    @property
    def name(self) -> str:
        return self._name

    @name.setter
    def name(self, value: str) -> None:
        self._set("name", value)

    @property
    def choices(self) -> tuple[SeedChoice, ...]:
        return self._choices

    @property
    def has_choices(self) -> bool:
        return len(self._choices) > 0

    @property
    def has_no_choices(self) -> bool:
        return not self.has_choices

    @property
    def chosen(self) -> tuple[SeedItem, ...]:
        """The checked items, in the order offered."""
        return tuple(choice.item for choice in self._choices if choice.is_checked)

    @property
    def error(self) -> str | None:
        return self._error

    @error.setter
    def error(self, value: str | None) -> None:
        if self._set("error", value):
            self.changed("has_error")

    @property
    def has_error(self) -> bool:
        return self._error is not None

    @property
    def busy(self) -> bool:
        return self._busy

    @busy.setter
    def busy(self, value: bool) -> None:
        if self._set("busy", value):
            self.changed("can_confirm")

    @property
    def can_confirm(self) -> bool:
        """The Add button is enabled: no add in progress (C#: ConfirmCommand.CanExecute)."""
        return not self._busy

    def confirm(self) -> None:
        if self.can_confirm:
            start(self._confirm(), _log, "adding a subscription with a folder")

    def cancel(self) -> None:
        self._cancel()

    def show_texts(self, texts: Texts) -> None:
        """The language changed: the agent's texts in it, the name and the choices kept."""
        form = texts.folder_form(self._agent)
        self._texts = form._replace(copy_field=texts.format_with(form.copy_field, self._master))
        self.changed("title", "help", "warning", "has_warning", "copy_field", "nothing_text")

    def reset(self, agent: AgentKind, texts: Texts, choices: tuple[SeedChoice, ...], master: str = "") -> None:
        """An empty form for `agent` offering `choices`, copied from the master `master` (its name)."""
        self._agent = agent
        self._master = master
        self.name = ""
        self.error = None
        if self._set("choices", choices):
            self.changed("has_choices", "has_no_choices")
        self.changed("agent", "can_use_token")
        self.show_texts(texts)
