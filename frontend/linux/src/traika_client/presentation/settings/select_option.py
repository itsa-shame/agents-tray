"""An option of a select box: the value the select's method gets and the text it shows
(UI/Common/Controls/SelectOption.cs). The settings' selects (agent, language, version, method, flag…) list these."""

from __future__ import annotations

from dataclasses import dataclass


@dataclass(frozen=True, slots=True)
class SelectOption[T]:
    value: T
    text: str
