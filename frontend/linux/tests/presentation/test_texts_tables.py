"""The string tables against `Texts` and each other (UI.Tests/Resources/TextsTests.cs: the resource checks)."""

from __future__ import annotations

import re
import subprocess
import sys
from collections.abc import Mapping
from pathlib import Path

import pytest

from agents_tray.domain import agents
from agents_tray.presentation.strings_en import STRINGS as ENGLISH
from agents_tray.presentation.strings_ru import STRINGS as RUSSIAN
from agents_tray.presentation.text_base import Text
from agents_tray.presentation.text_format import format_invariant
from agents_tray.presentation.texts import Texts, texts_for
from agents_tray.protocol.models import Language

LINUX = Path(__file__).resolve().parents[2]
TABLES: Mapping[Language, Mapping[str, str]] = {Language.EN: ENGLISH, Language.RU: RUSSIAN}
_PLACEHOLDER = re.compile(r"\{\d+[^{}]*\}")
# The descriptions of the agents' known flags and variables, looked up by a key the Domain builds (not properties).
_HELP_KEY = re.compile(
    rf"(Flag({'|'.join(agents.display_name(agent) for agent in agents.ALL)})|Env|TrayVariable)[A-Z][A-Za-z]*"
)


def _placeholders(text: str) -> set[str]:
    return set(_PLACEHOLDER.findall(text.replace("{{", "").replace("}}", "")))


def _properties() -> dict[str, str]:
    """Every text property of `Texts`, its Python name to its resource name."""
    return {
        name: member.key for klass in Texts.__mro__ for name, member in vars(klass).items() if isinstance(member, Text)
    }


def test_both_tables_hold_the_same_keys() -> None:
    assert sorted(ENGLISH) == sorted(RUSSIAN)


def test_both_tables_have_the_same_placeholders_per_key() -> None:
    differing = [key for key in ENGLISH if _placeholders(ENGLISH[key]) != _placeholders(RUSSIAN[key])]
    assert differing == []


@pytest.mark.parametrize("language", list(Language))
def test_every_key_texts_use_is_in_the_table(language: Language) -> None:
    assert Texts.text_keys() <= TABLES[language].keys()


@pytest.mark.parametrize("language", list(Language))
def test_every_text_in_the_table_is_a_property_or_a_known_help(language: Language) -> None:
    extra = sorted(key for key in TABLES[language] if key not in Texts.text_keys() and not _HELP_KEY.fullmatch(key))
    assert extra == []


@pytest.mark.parametrize("language", list(Language))
def test_every_text_is_filled_in(language: Language) -> None:
    blank = sorted(key for key, value in TABLES[language].items() if not value.strip())
    assert blank == []


@pytest.mark.parametrize("language", list(Language))
def test_each_property_reads_its_own_text(language: Language) -> None:
    texts = texts_for(language)
    properties = _properties()

    assert len(set(properties.values())) == len(properties)
    for name, key in properties.items():
        assert getattr(texts, name) == TABLES[language][key], name


@pytest.mark.parametrize("language", list(Language))
def test_every_text_formats_as_dotnet_would(language: Language) -> None:
    # No text holds a format the port cannot render: a specifier, a stray brace, an index past {2}.
    for key, text in TABLES[language].items():
        assert format_invariant(text, "a", "b", "c").count("{") == text.count("{{"), key


def test_the_tables_match_the_resources() -> None:
    result = subprocess.run(
        [sys.executable, str(LINUX / "tools" / "gen_texts.py"), "--check"],
        capture_output=True,
        text=True,
        check=False,
    )
    assert result.returncode == 0, result.stderr
