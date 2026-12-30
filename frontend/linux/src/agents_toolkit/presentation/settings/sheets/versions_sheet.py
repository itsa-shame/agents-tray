"""An Installations sheet (docs/settings-sheets/PLAN.md; the Windows client's
Components/Settings/ViewModels/Sheets/VersionsSheetViewModel.cs): its first step picks what runs (the install method,
the version, or only what removing the install does) with the command it runs; its action opens a terminal doing it,
and the second step waits for the page's scan to show the result. Close is offered all the time: the terminal goes on
without the sheet. The picks and the plans are the settings' own, as on the page."""

from __future__ import annotations

from collections.abc import Callable
from enum import Enum

from agents_toolkit.presentation.sheets.sheet_step import SheetStep, path
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.texts import Texts

Waiting = Callable[[], str | None]


class VersionsSheetKind(Enum):
    INSTALL = "install"
    SWITCH = "switch"
    UNINSTALL = "uninstall"


class VersionsSheet(SheetViewModel):
    def __init__(
        self,
        kind: VersionsSheetKind,
        texts: Texts,
        title: Callable[[Texts], str],
        can_run: Callable[[], bool],
        run: Callable[[], Waiting],
        subject: str = "",
    ) -> None:
        """`title`: the sheet's title in the language given; `can_run`: the picks can run now; `run` opens the terminal
        and returns what tells the result once the scan shows it (None until then); `subject`: the install switched,
        or what removing it does ("" for an install)."""
        super().__init__(texts)
        self._kind = kind
        self._title = title
        self._can_run = can_run
        self._run = run
        self._subject = subject
        self._waiting: Waiting | None = None
        self._done_text: str | None = None
        self._wait_text = ""

    @property
    def kind(self) -> VersionsSheetKind:
        return self._kind

    @property
    def is_install(self) -> bool:
        return self._kind == VersionsSheetKind.INSTALL

    @property
    def is_switch(self) -> bool:
        return self._kind == VersionsSheetKind.SWITCH

    @property
    def is_uninstall(self) -> bool:
        return self._kind == VersionsSheetKind.UNINSTALL

    @property
    def is_choice_step(self) -> bool:
        """The first step: what runs."""
        return self._waiting is None

    @property
    def subject(self) -> str:
        return self._subject

    @property
    def has_subject(self) -> bool:
        return len(self._subject) > 0

    @property
    def done_text(self) -> str | None:
        """The result once the scan shows it; None while waiting."""
        return self._done_text

    @property
    def has_done(self) -> bool:
        return self._done_text is not None

    @property
    def id(self) -> str:
        return self._kind.value

    @property
    def title(self) -> str:
        return self._title(self.t)

    @property
    def steps(self) -> tuple[SheetStep, ...]:
        t = self.t
        names = {
            VersionsSheetKind.INSTALL: (("Method", t.versions_step_method), ("Install", t.versions_step_install)),
            VersionsSheetKind.SWITCH: (("Version", t.versions_step_version), ("Switch", t.versions_step_switch)),
            VersionsSheetKind.UNINSTALL: (("Check", t.versions_step_check), ("Uninstall", t.versions_step_uninstall)),
        }[self._kind]
        return path(names, 0 if self.is_choice_step else 1)

    @property
    def primary_text(self) -> str | None:
        if not self.is_choice_step:
            return None
        t = self.t
        return {
            VersionsSheetKind.INSTALL: t.versions_install_run,
            VersionsSheetKind.SWITCH: t.versions_switch_run,
            VersionsSheetKind.UNINSTALL: t.uninstall_confirm,
        }[self._kind]

    @property
    def primary_id(self) -> str:
        return f"versions-{self.id}-run"

    @property
    def can_primary(self) -> bool:
        return self._can_run()

    @property
    def close_text(self) -> str:
        return self.t.cancel if self.is_choice_step else self.t.close

    @property
    def busy_text(self) -> str | None:
        return self._wait_text if not self.is_choice_step and not self.has_done else None

    def refresh(self) -> None:
        """The page was built again (a scan, a feed, a plan): the action follows, a wait may end."""
        if self._waiting is not None and self._done_text is None:
            done = self._waiting()
            if done is not None:
                self._done_text = done
                self.changed("done_text", "has_done")
        self.raise_frame()

    def _primary(self) -> None:
        t = self.t
        self._wait_text = {
            VersionsSheetKind.INSTALL: t.versions_wait_install,
            VersionsSheetKind.SWITCH: t.versions_wait_switch,
            VersionsSheetKind.UNINSTALL: t.versions_wait_uninstall,
        }[self._kind]
        self._waiting = self._run()
        self.changed("is_choice_step")
        self.refresh()
