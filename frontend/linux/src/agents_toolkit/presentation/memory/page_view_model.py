"""The page open in the memory browser (docs/memory-browser/PLAN.md; the Windows client's
Components/Memory/ViewModels/MemoryPageViewModel.cs and MemoryPageViewModel.Edit.cs): its facts, its text (as Markdown
or as written), its versions and what each changed, and its edit in place.

A save names the version the edit started from; a page changed meanwhile stays, the edited text stays too, and the user
may save it over the newer version, which the page's versions keep.
"""

from __future__ import annotations

import logging
from dataclasses import replace

from agents_toolkit.events import Signal
from agents_toolkit.presentation.memory.browser_actions import MemoryBrowserActions
from agents_toolkit.presentation.memory.browser_list import MemoryDiffRow, MemoryVersionRow, diff_row
from agents_toolkit.presentation.settings.vm_support import NotifyingModel, start
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import MemoryPageInfo, MemoryPageText, MemorySaveOutcome
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)

_PAGE = (
    "page",
    "title",
    "project_text",
    "kind_text",
    "path_text",
    "added_text",
    "changed_text",
    "session_text",
)

_TEXT = (
    "body",
    "versions",
    "has_versions",
    "diff",
    "is_markdown",
    "mode_text",
    "shows_markdown",
    "shows_source",
    "shows_diff",
    "is_diff_empty",
    "can_edit",
    "is_read_only",
    "is_editing",
    "can_save",
    "is_conflict",
    "shows_session_note",
    "error",
)

_SESSION_KIND = "session"
"""The store's kind of a session's summary."""


class MemoryPageViewModel(NotifyingModel):
    def __init__(self, actions: MemoryBrowserActions, texts: Texts) -> None:
        super().__init__()
        self._actions = actions
        self._t = texts
        self._page: MemoryPageInfo | None = None
        self._body = ""
        self._versions: tuple[MemoryVersionRow, ...] = ()
        self._version: str | None = None
        """The version whose change is shown; None: the page's text."""
        self._version_id = ""
        """The version `body` is of; empty until the text is read."""
        self._may_edit = False
        self._diff: tuple[MemoryDiffRow, ...] = ()
        self._diff_read = False
        self._error: str | None = None
        self._is_markdown = True
        self._is_editing = False
        self._is_conflict = False
        self._saving = False
        self._draft = ""
        self._ticket = 0
        self.page_changed = Signal()
        """Another page is shown: the view scrolls its text back to the top."""
        self.saved = Signal()
        """The page has the edited text: the list is read again."""

    @property
    def t(self) -> Texts:
        return self._t

    @property
    def page(self) -> MemoryPageInfo | None:
        """The chosen page; None: nothing is chosen yet."""
        return self._page

    @property
    def title(self) -> str:
        return self._page.title if self._page is not None else ""

    @property
    def project_text(self) -> str:
        return self._t.memory_project(self._page.project) if self._page is not None else ""

    @property
    def kind_text(self) -> str:
        return self._t.memory_kind(self._page.kind) if self._page is not None else ""

    @property
    def path_text(self) -> str:
        return self._page.path if self._page is not None else ""

    @property
    def added_text(self) -> str:
        page = self._page
        if page is None:
            return ""
        return self._t.memory_when_and_who(page.added, self._actions.memory_writer_name(page.added_by))

    @property
    def changed_text(self) -> str:
        """Empty for a page never changed since it was added."""
        page = self._page
        if page is None or page.versions < 2:
            return ""
        return self._t.memory_when_and_who(page.changed, self._actions.memory_writer_name(page.changed_by))

    @property
    def session_text(self) -> str:
        """The session of the agent that wrote it last, else of the one that added it."""
        page = self._page
        return (page.changed_by.session_id or page.added_by.session_id or "") if page is not None else ""

    @property
    def body(self) -> str:
        """The page's present text."""
        return self._body

    @property
    def versions(self) -> tuple[MemoryVersionRow, ...]:
        return self._versions

    @property
    def has_versions(self) -> bool:
        """Not while the text is edited: a version would take its place."""
        return len(self._versions) > 0 and not self._is_editing

    @property
    def diff(self) -> tuple[MemoryDiffRow, ...]:
        """What the chosen version changed."""
        return self._diff

    @property
    def shows_diff(self) -> bool:
        return self._page is not None and self._version is not None

    @property
    def is_diff_empty(self) -> bool:
        """The first version, or one that wrote the same text: there is no line to show."""
        return self.shows_diff and self._diff_read and not self._diff

    @property
    def shows_body(self) -> bool:
        return self._page is not None and self._version is None and not self._is_editing

    @property
    def is_markdown(self) -> bool:
        """The text is shown as Markdown; False: as it is written. Kept from page to page."""
        return self._is_markdown

    @property
    def mode_text(self) -> str:
        return self._t.memory_show_source if self._is_markdown else self._t.memory_show_markdown

    @property
    def shows_markdown(self) -> bool:
        return self.shows_body and self._is_markdown

    @property
    def shows_source(self) -> bool:
        return self.shows_body and not self._is_markdown

    @property
    def can_edit(self) -> bool:
        """The text is here and may be edited."""
        return self.shows_body and len(self._version_id) > 0 and self._may_edit

    @property
    def is_read_only(self) -> bool:
        """A page the store writes itself: a line says why there is no Edit."""
        return self.shows_body and len(self._version_id) > 0 and not self._may_edit

    @property
    def is_editing(self) -> bool:
        return self._is_editing

    @property
    def shows_session_note(self) -> bool:
        """While a session's summary is edited: a line says what becomes of the edit when the session goes on."""
        page = self._page
        return self._is_editing and not self._is_conflict and page is not None and page.kind == _SESSION_KIND

    @property
    def draft(self) -> str:
        """The edited text."""
        return self._draft

    @draft.setter
    def draft(self, value: str) -> None:
        if value != self._draft:
            self._draft = value
            self.changed("draft", "can_save")

    @property
    def has_changes(self) -> bool:
        """There is an edit a close or another page would lose."""
        return self._is_editing and self._draft != self._body

    @property
    def can_save(self) -> bool:
        return self.has_changes and not self._saving

    @property
    def is_conflict(self) -> bool:
        """The page was changed since the edit began: Save over is offered."""
        return self._is_conflict

    @property
    def error(self) -> str | None:
        return self._error

    def show(self, page: MemoryPageInfo) -> None:
        start(self.show_async(page), _log, "memory: opening a page")

    async def show_async(self, page: MemoryPageInfo) -> None:
        """Opens the page: its facts at once, its text and versions when they are read."""
        self._ticket += 1
        ticket = self._ticket
        self._page = page
        self._body = ""
        self._versions = ()
        self._version = None
        self._version_id = ""
        self._diff = ()
        self._error = None
        self._is_editing = False
        self._is_conflict = False
        self.changed(*_PAGE, *_TEXT)
        self.page_changed.emit()
        try:
            text = await self._actions.memory_page(page)
        except BackendError as error:
            if ticket == self._ticket:
                self._fail(error)
            return
        if ticket == self._ticket:
            self._show_text(text)

    def show_texts(self, texts: Texts) -> None:
        self._set("t", texts)
        self.changed(*_PAGE, *_TEXT)

    def toggle_mode(self) -> None:
        self._is_markdown = not self._is_markdown
        self.changed(*_TEXT)

    def choose_version(self, version_id: str | None) -> None:
        start(self.show_version_async(version_id), _log, "memory: reading a version")

    async def show_version_async(self, version_id: str | None) -> None:
        """What the version changed; None: the page's text again."""
        page = self._page
        if page is None:
            return
        self._ticket += 1
        ticket = self._ticket
        self._version = version_id
        self._versions = tuple(replace(row, is_selected=row.version_id == version_id) for row in self._versions)
        self._diff = ()
        self._diff_read = False
        self._error = None
        self.changed(*_TEXT)
        if version_id is None:
            return
        try:
            lines = await self._actions.memory_page_diff(page, version_id)
        except BackendError as error:
            if ticket == self._ticket:
                self._fail(error)
            return
        if ticket == self._ticket:
            self._diff = tuple(diff_row(line) for line in lines)
            self._diff_read = True
            self.changed(*_TEXT)

    # The edit.

    def edit(self) -> None:
        if not self.can_edit:
            return
        self._draft = self._body
        self._is_editing = True
        self._is_conflict = False
        self._error = None
        self.changed("draft", *_TEXT)

    def end_edit(self) -> None:
        """The edit dropped, the page's text shown again."""
        self._is_editing = False
        self._is_conflict = False
        self._error = None
        self._draft = ""
        self.changed("draft", *_TEXT)

    def save(self) -> None:
        start(self.save_async(), _log, "memory: saving a page")

    def save_over(self) -> None:
        start(self.save_over_async(), _log, "memory: saving over a page")

    async def save_async(self) -> None:
        page = self._page
        if not self.can_save or page is None:
            return
        self._saving = True
        self._is_conflict = False
        self._error = None
        self.changed(*_TEXT)
        text = self._draft
        try:
            outcome = await self._actions.save_memory_page(page, self._version_id, text)
        except BackendError as error:
            self._saving = False
            self._fail(error)
            return
        self._saving = False
        if outcome is MemorySaveOutcome.CONFLICT:
            self._is_conflict = True
            self._error = self._t.memory_edit_conflict
            self.changed(*_TEXT)
            return
        self._body = text
        self.end_edit()
        self.saved.emit()

    async def save_over_async(self) -> None:
        """The edited text over the page's newest version, whatever that is now."""
        page = self._page
        if not self._is_conflict or page is None:
            return
        try:
            self._version_id = (await self._actions.memory_page(page)).version_id
        except BackendError as error:
            self._fail(error)
            return
        await self.save_async()

    def _show_text(self, text: MemoryPageText) -> None:
        self._body = text.body
        self._version_id = text.version_id
        self._may_edit = text.can_edit
        # One version: there is nothing to compare, and the facts above say who wrote it.
        if len(text.versions) > 1:
            self._versions = (
                MemoryVersionRow(None, self._t.memory_version_now, True),
                *(
                    MemoryVersionRow(
                        version.id,
                        self._t.memory_when_and_who(version.time, self._actions.memory_writer_name(version.writer)),
                    )
                    for version in text.versions
                ),
            )
        self.changed(*_TEXT)

    def _fail(self, error: BackendError) -> None:
        self._error = f"{self._t.action_error}: {error.message}"
        self.changed(*_TEXT)
