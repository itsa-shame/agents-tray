"""The base of `Texts`: a language's string table, its lookup and the text properties (UI/Resources/Texts.cs: `Get`,
Texts.Versions.cs: `Format`, `FormatWith`).

C# declares a property per text whose getter looks the text up under the property's name. Here a `Text` descriptor
does the same under the resource name it is given: `app_title = Text("AppTitle")` reads like a read-only `str`
attribute on an instance.
"""

from __future__ import annotations

from collections.abc import Mapping
from typing import Self, overload

from agents_toolkit.presentation.text_format import format_invariant
from agents_toolkit.protocol.models import Language


class MissingTextError(LookupError):
    """A text missing from a language's table: a mistake in the resources, not data.

    C# throws MissingManifestResourceException there."""


class TextsBase:
    """One language's texts; `Texts` (texts.py) adds the properties and methods of each area."""

    __slots__ = ("_language", "_strings")

    def __init__(self, language: Language, strings: Mapping[str, str]) -> None:
        self._language = language
        self._strings = strings

    @property
    def language(self) -> Language:
        return self._language

    @classmethod
    def text_keys(cls) -> frozenset[str]:
        """The resource names of every text property (C#'s tests read them with reflection)."""
        return frozenset(
            member.key for klass in cls.__mro__ for member in vars(klass).values() if isinstance(member, Text)
        )

    def text(self, key: str) -> str:
        """The text named `key`; a missing one raises `MissingTextError`."""
        value = self._strings.get(key)
        if value is None:
            raise MissingTextError(f"The text '{key}' is missing from the {self._language.value} resources.")
        return value

    def format_with(self, format_text: str, *values: object) -> str:
        """`format_text` (one of these texts) with its `{0}`, `{1}`… filled as .NET's invariant culture does."""
        return format_invariant(format_text, *values)


class Text:
    """A text property: the text of the instance's language under `key`."""

    __slots__ = ("key",)

    def __init__(self, key: str) -> None:
        self.key = key

    @overload
    def __get__(self, instance: None, owner: type[TextsBase]) -> Self: ...

    @overload
    def __get__(self, instance: TextsBase, owner: type[TextsBase]) -> str: ...

    def __get__(self, instance: TextsBase | None, owner: type[TextsBase]) -> Self | str:
        return self if instance is None else instance.text(self.key)
