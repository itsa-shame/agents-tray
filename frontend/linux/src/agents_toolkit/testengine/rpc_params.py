"""A request's `params` read with checks that answer a bad request as InvalidParams, and the locator it names
(Channel/RpcParams.cs, Services/Ui/Models/UiTarget.cs)."""

from __future__ import annotations

from collections.abc import Mapping
from dataclasses import dataclass
from typing import cast

from agents_toolkit.testengine.errors import bad_params


@dataclass(frozen=True, slots=True)
class UiTarget:
    """A locator: the AutomationId path to a control, each id looked up inside the control the previous one found
    (`("subscription:work", "rename")`), in one window (`card`, `history`, `settings`) or in any."""

    window: str | None
    path: tuple[str, ...]

    @staticmethod
    def of(automation_id: str, window: str | None = None) -> UiTarget:
        return UiTarget(window, (automation_id,))

    def __str__(self) -> str:
        return ("" if self.window is None else self.window + ": ") + " > ".join(self.path)


class RpcParams:
    """The `params` object of a request (anything else reads as empty)."""

    def __init__(self, raw: object) -> None:
        self._raw: Mapping[str, object] = as_object(raw) or {}

    @property
    def raw(self) -> Mapping[str, object]:
        return self._raw

    def has(self, name: str) -> bool:
        """Present and not null."""
        return self._raw.get(name) is not None

    def string(self, name: str) -> str:
        value = self.optional_string(name)
        if value is None:
            raise bad_params(f"'{name}' is required.")
        return value

    def optional_string(self, name: str) -> str | None:
        value = self._raw.get(name)
        if value is None:
            return None
        if not isinstance(value, str):
            raise bad_params(f"'{name}' must be a string.")
        return value

    def integer(self, name: str, fallback: int) -> int:
        value = self._raw.get(name)
        if value is None:
            return fallback
        if isinstance(value, bool) or not isinstance(value, int):
            raise bad_params(f"'{name}' must be an integer.")
        return value

    def optional_bool(self, name: str) -> bool | None:
        value = self._raw.get(name)
        if value is None:
            return None
        if not isinstance(value, bool):
            raise bad_params(f"'{name}' must be true or false.")
        return value

    def strings(self, name: str) -> tuple[str, ...]:
        value = self._raw.get(name)
        if value is None:
            raise bad_params(f"'{name}' is required.")
        if not isinstance(value, list):
            raise bad_params(f"'{name}' must be an array.")
        items: list[str] = []
        for item in value:  # pyright: ignore[reportUnknownVariableType]
            if not isinstance(item, str):
                raise bad_params(f"'{name}' must hold strings.")
            items.append(item)
        return tuple(items)

    def target(self, name: str = "target") -> UiTarget:
        """`{"target": {"window": "settings", "path": ["subscription:work", "rename"]}}`, `{"target": {"id": "x"}}`,
        or the short form `{"target": "settings-ok"}` (one id, any window)."""
        value = self._raw.get(name)
        if value is None:
            raise bad_params(f"'{name}' is required.")
        if isinstance(value, str):
            return UiTarget.of(value)
        target = as_object(value)
        if target is None:
            raise bad_params(f"'{name}' must be an id or an object.")
        inner = RpcParams(target)
        path = inner.strings("path") if inner.has("path") else (inner.string("id"),)
        if not path or any(not item.strip() for item in path):
            raise bad_params(f"'{name}.path' must hold ids.")
        return UiTarget(inner.optional_string("window"), path)


def as_object(value: object) -> dict[str, object] | None:
    """A JSON object as a dict with string keys; None for any other value."""
    if not isinstance(value, dict):
        return None
    return {str(key): item for key, item in cast(dict[object, object], value).items()}


EMPTY = RpcParams({})
