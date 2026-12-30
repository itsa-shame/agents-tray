"""The review before a folder's first copy to a server (decisions 18 and 19; `folders.map` without answers; the Windows
client's Components/Folders/ViewModels/FolderReviewViewModel.cs): what the folder is (a repository: history by git; else
plain files), git's rules and the paths git ignores now (not copied, shown), the own patterns (editable; the default
list for a folder without git), and for a CRLF tree the line-ending question with LF recommended (refused while there
are uncommitted changes). Confirm gives the answers; the shell maps the folder with them and, for a launch, launches
again.

What a view shows (fixed for the window's life): t, title, intro, kind_text, review, git_rules_text, has_git_rules,
ignored_now_text, has_ignored_now, has_crlf, crlf_text, lf_blocked, lf_allowed, confirm_text, for_launch. What it
watches: own_patterns (two-way), line_endings, switch_to_lf, keep_crlf, error, has_error, is_busy (the shell sets it
while it maps). Its controls: choose_lf(), choose_crlf(), confirm(), cancel(). Events: `confirmed`
(Event[FolderAnswers], checked here first), `cancelled` (Signal: Cancel; the shell treats the window's close the same).
"""

from __future__ import annotations

from agents_toolkit.domain.folders import MAX_IGNORED_NOW
from agents_toolkit.events import Event, Signal
from agents_toolkit.presentation.folders import ignore_lines
from agents_toolkit.presentation.settings.vm_support import NotifyingModel
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import FolderAnswers, FolderReview, LineEndingChoice


class FolderReviewViewModel(NotifyingModel):
    _error: str | None = None
    _is_busy: bool = False

    def __init__(self, review: FolderReview, machine_name: str, for_launch: bool, texts: Texts) -> None:
        super().__init__()
        self._review = review
        self._machine_name = machine_name
        self._for_launch = for_launch
        self._texts = texts
        self._own_patterns = ignore_lines.text(review.ignores)
        if review.crlf is None:
            self._line_endings = LineEndingChoice.NONE
        else:
            self._line_endings = LineEndingChoice.CRLF if review.crlf.uncommitted else LineEndingChoice.LF
        self.confirmed = Event[FolderAnswers]()
        self.cancelled = Signal()

    @property
    def t(self) -> Texts:
        return self._texts

    @property
    def title(self) -> str:
        return self._texts.format_with(self._texts.review_title, self._machine_name)

    @property
    def intro(self) -> str:
        return self._texts.format_with(self._texts.review_intro, self._review.local_folder, self._machine_name)

    @property
    def kind_text(self) -> str:
        return self._texts.review_repository if self._review.repository else self._texts.review_plain_folder

    @property
    def review(self) -> FolderReview:
        return self._review

    @property
    def git_rules_text(self) -> str:
        """Git's rules as the synchronization's patterns, one a line; "none" without them."""
        return "\n".join(self._review.git_ignores) if self._review.git_ignores else self._texts.git_rules_none

    @property
    def has_git_rules(self) -> bool:
        return self._review.repository

    @property
    def ignored_now_text(self) -> str:
        ignored = self._review.ignored_now
        more = (
            "\n" + self._texts.format_with(self._texts.review_ignored_more, MAX_IGNORED_NOW)
            if len(ignored) >= MAX_IGNORED_NOW
            else ""
        )
        return "\n".join(ignored) + more

    @property
    def has_ignored_now(self) -> bool:
        return len(self._review.ignored_now) > 0

    @property
    def own_patterns(self) -> str:
        """The own patterns as typed, one a line."""
        return self._own_patterns

    @own_patterns.setter
    def own_patterns(self, value: str) -> None:
        if self._set("own_patterns", value):
            self._set_error(None)

    @property
    def has_crlf(self) -> bool:
        return self._review.crlf is not None

    @property
    def crlf_text(self) -> str:
        crlf = self._review.crlf
        return self._texts.format_with(self._texts.review_crlf_text, crlf.files) if crlf is not None else ""

    @property
    def line_endings(self) -> LineEndingChoice:
        """LF, the recommendation, unless uncommitted changes refuse it; then CRLF."""
        return self._line_endings

    @property
    def switch_to_lf(self) -> bool:
        return self._line_endings == LineEndingChoice.LF

    @property
    def keep_crlf(self) -> bool:
        return self._line_endings == LineEndingChoice.CRLF

    @property
    def lf_blocked(self) -> bool:
        """The tree has uncommitted changes: LF cannot be chosen until they are committed."""
        return self._review.crlf is not None and self._review.crlf.uncommitted

    @property
    def lf_allowed(self) -> bool:
        return not self.lf_blocked

    @property
    def confirm_text(self) -> str:
        """ "Copy and start" for a launch, "Copy" from the settings."""
        return self._texts.review_confirm_launch if self._for_launch else self._texts.review_confirm_map

    @property
    def for_launch(self) -> bool:
        return self._for_launch

    @property
    def error(self) -> str | None:
        return self._error

    @property
    def has_error(self) -> bool:
        return self._error is not None

    @property
    def is_busy(self) -> bool:
        return self._is_busy

    @is_busy.setter
    def is_busy(self, value: bool) -> None:
        self._set("is_busy", value)

    def choose_lf(self) -> None:
        if self.lf_allowed:
            self._choose(LineEndingChoice.LF)

    def choose_crlf(self) -> None:
        self._choose(LineEndingChoice.CRLF)

    def answers(self) -> FolderAnswers | None:
        """The answers as the review shows them now; None (and the error shown) when a pattern does not read."""
        patterns = ignore_lines.patterns(self._own_patterns)
        invalid = ignore_lines.first_invalid(patterns)
        if invalid is not None:
            self._set_error(self._texts.format_with(self._texts.ignore_invalid, invalid))
            return None
        endings = self._line_endings if self.has_crlf else LineEndingChoice.NONE
        return FolderAnswers(ignores=patterns, line_endings=endings)

    def confirm(self) -> None:
        if self._is_busy:
            return
        answers = self.answers()
        if answers is not None:
            self.confirmed.emit(answers)

    def cancel(self) -> None:
        self.cancelled.emit()

    def _choose(self, choice: LineEndingChoice) -> None:
        if self._set("line_endings", choice):
            self.changed("switch_to_lf", "keep_crlf")

    def _set_error(self, error: str | None) -> None:
        if self._set("error", error):
            self.changed("has_error")
