"""A session row's tooltip (UI/Components/Tips/Models/SessionTip.cs, TipFact.cs).

In sections: the full title; agent · subscription (· state); the context (bar, percentage and tokens, or that there is
no data); the prompts (finished sessions); labelled facts (model, when it started or was last active); the folder. The
view gives it a fixed width and cuts what does not fit.
"""

from __future__ import annotations

from dataclasses import dataclass


@dataclass(frozen=True, slots=True)
class TipFact:
    """A labelled line of a session's tooltip ("Model", "Started")."""

    label: str
    value: str


@dataclass(frozen=True, slots=True)
class SessionTip:
    title: str
    subtitle: str
    context_label: str
    has_context: bool
    context_percent: float
    context_text: str
    context_warn: bool
    prompts_label: str
    prompts: tuple[str, ...]
    facts: tuple[TipFact, ...]
    folder: str

    @property
    def has_prompts(self) -> bool:
        return bool(self.prompts)


EMPTY_TIP = SessionTip("", "", "", False, 0.0, "", False, "", (), (), "")
