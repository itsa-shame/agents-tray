"""The .NET string semantics, ids, stored-value checks and shell quoting (Domain/Ids.cs, ValueChecks.cs,
Processes/ShellQuote.cs; no C# tests of their own)."""

from __future__ import annotations

from agents_toolkit.domain import ids, shell_quote, text, value_checks


def test_trim_takes_dotnet_white_space_only() -> None:
    assert text.trim(chr(0xA0) + " a\t" + chr(0x3000)) == "a"
    assert text.trim(chr(0x1C) + "a") == chr(0x1C) + "a"
    assert text.is_null_or_white_space(None)
    assert text.is_null_or_white_space(" \n")
    assert not text.is_null_or_white_space(" a ")


def test_case_mapping_is_simple_and_per_character() -> None:
    assert text.lower_invariant("ΟΔΟΣ") == "οδοσ"
    assert text.lower_invariant(chr(0x130) + "A") == "ia"
    assert text.upper_invariant("straße") == "STRAßE"
    assert text.equals_ignore_case("Straße", "STRAßE")
    assert not text.equals_ignore_case("ı", "I")
    assert text.equals_ignore_case(None, None)
    assert not text.equals_ignore_case("a", None)
    assert text.distinct_ignore_case(["A", "b", "a", "B"]) == ["A", "b"]


def test_lengths_and_cuts_count_utf16_units() -> None:
    assert text.utf16_length("a😀") == 3
    assert text.cut("a😀b", 2) == "a"
    assert text.cut("a😀b", 3) == "a😀"
    assert text.cut("abc", 5) == "abc"
    assert sorted([chr(0xFFFF), "😀"], key=text.ordinal_key) == ["😀", chr(0xFFFF)]


def test_characters_are_classified_as_dotnet_does() -> None:
    assert text.is_control(chr(0x85))
    assert not text.is_control(" ")
    assert text.is_letter_or_digit("ж")
    assert not text.is_letter_or_digit("²")
    assert not text.is_letter_or_digit("𝐀")


def test_session_and_account_ids_are_checked_strictly() -> None:
    assert ids.is_session_id("11111111-2222-4333-8444-555555555555")
    assert not ids.is_session_id("abc\n")
    assert not ids.is_session_id("a" * 65)
    assert not ids.is_session_id(None)
    assert ids.is_account_id("work-2")
    assert not ids.is_account_id("-work")
    assert not ids.is_account_id("Work")
    assert not ids.is_account_id(None)


def test_account_ids_come_from_the_name() -> None:
    assert ids.account_id_for("  My Work!  ", []) == "my-work"
    assert ids.account_id_for("Личный", []) == "account"
    assert ids.account_id_for("work", ["work", "work-2"]) == "work-3"
    assert ids.account_id_for("a" * 29 + " b", []) == "a" * 29
    assert ids.account_id_for(chr(0x130) + "x", []) == "ix"


def test_stored_values_are_checked() -> None:
    assert value_checks.full_path("/home/user/site") == "/home/user/site"
    assert value_checks.full_path("site") is None
    assert value_checks.full_path("") is None
    assert value_checks.full_path("/" + "x" * value_checks.MAX_FOLDER_LENGTH) is None
    assert value_checks.trimmed("  foot ", 10) == "foot"
    assert value_checks.trimmed("   ", 10) is None
    assert value_checks.trimmed("kitty", 3) is None
    assert value_checks.cut("  kitty ", 3) == "kit"
    assert value_checks.cut(" ", 3) is None
    assert value_checks.cut(None, 3) is None


def test_posix_quoting_keeps_every_character_literal() -> None:
    assert shell_quote.posix("it's") == "'it'\\''s'"
    assert shell_quote.join(["a b", "$HOME"]) == "'a b' '$HOME'"
