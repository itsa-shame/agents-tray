"""Subscriptions (Domain.Tests/Accounts/AccountsStateTests.cs, CodexAccountsTests.cs)."""

from __future__ import annotations

import dataclasses
from datetime import UTC, datetime

import pytest

from agents_tray.domain import accounts
from agents_tray.protocol.models import AccountError, AccountsChange, AccountsState, AgentKind

TOKEN = "sk-ant-oat01-abcdefghijklmnopqrstuvwxyz0123456789"
NOW = datetime.fromtimestamp(1_794_917_000, tz=UTC)


def reversing(token: str) -> str:
    return token[::-1]


def plain(token: str) -> str:
    return token


def value(change: AccountsChange) -> AccountsState:
    assert change.value is not None
    return change.value


def with_work(state: AccountsState | None = None, name: str = "Work") -> AccountsState:
    return value(accounts.add_with_token(state or accounts.initial(NOW), name, TOKEN, reversing, NOW))


def ids(state: AccountsState, agent: AgentKind) -> list[str]:
    return [account.id for account in accounts.of(state, agent)]


# AccountsStateTests


def test_starts_with_the_main_account_as_default() -> None:
    state = accounts.initial(NOW)

    (main,) = accounts.of(state, AgentKind.CLAUDE)
    assert main.is_main
    assert main.id == accounts.MAIN_ID
    assert accounts.default(state) == main


def test_adds_an_account_with_a_protected_token_without_touching_the_old_state() -> None:
    initial = accounts.initial(NOW)

    result = accounts.add_with_token(initial, "  Work  ", " " + TOKEN + " ", reversing, NOW)

    assert accounts.is_ok(result)
    added = value(result).accounts[-1]
    assert added.id == "work"
    assert added.name == "Work"
    assert not added.is_main
    assert added.protected_token is not None
    assert reversing(added.protected_token) == TOKEN
    assert len(accounts.of(initial, AgentKind.CLAUDE)) == 1


def test_ids_stay_unique_and_safe() -> None:
    state = with_work()
    state = with_work(state, "work!")
    state = with_work(state, "Личный")

    assert ids(state, AgentKind.CLAUDE) == ["main", "work", "work-2", "account"]


@pytest.mark.parametrize(
    ("name", "token", "expected"),
    [
        ("", TOKEN, AccountError.NAME_REQUIRED),
        ("   ", TOKEN, AccountError.NAME_REQUIRED),
        ("Main", TOKEN, AccountError.NAME_TAKEN),
        ("A name that is far too long for a row in the card", TOKEN, AccountError.NAME_TOO_LONG),
        ("Work", "", AccountError.TOKEN_INVALID),
        ("Work", "sk-ant-oat01-has space inside-xxxxxxxxxxxxxxxx", AccountError.TOKEN_INVALID),
        ("Work", "not-a-claude-token-xxxxxxxxxxxxxxxxxx", AccountError.TOKEN_INVALID),
        ("Work", "sk-ant-short", AccountError.TOKEN_INVALID),
    ],
)
def test_validates_names_and_tokens(name: str, token: str, expected: AccountError) -> None:
    result = accounts.add_with_token(accounts.initial(NOW), name, token, reversing, NOW)

    assert not accounts.is_ok(result)
    assert result.error == expected


def test_sets_and_resets_the_default() -> None:
    state = with_work()

    with_default = value(accounts.set_default(state, "work"))
    assert accounts.default(with_default).id == "work"

    removed = value(accounts.remove(with_default, "work"))
    assert accounts.default(removed).id == accounts.MAIN_ID
    assert len(accounts.of(removed, AgentKind.CLAUDE)) == 1


def test_the_main_account_cannot_be_removed_and_unknown_ids_fail() -> None:
    state = accounts.initial(NOW)

    assert accounts.remove(state, "main").error == AccountError.MAIN_IMMUTABLE
    assert accounts.remove(state, "nope").error == AccountError.NOT_FOUND
    assert accounts.set_default(state, "nope").error == AccountError.NOT_FOUND


def test_renames_keep_the_id() -> None:
    state = with_work()

    renamed = value(accounts.rename(state, "work", "Office"))

    found = accounts.find(renamed, "work")
    assert found is not None
    assert found.name == "Office"
    assert accounts.rename(renamed, "work", "main").error == AccountError.NAME_TAKEN


# CodexAccountsTests


def test_the_initial_state_has_a_main_account_per_agent_with_subscriptions() -> None:
    state = accounts.initial(NOW)

    assert [account.id for account in state.accounts] == ["main", "codex", "antigravity"]
    assert accounts.main_of(state, AgentKind.CLAUDE).agent == AgentKind.CLAUDE
    assert accounts.main_of(state, AgentKind.CODEX).agent == AgentKind.CODEX
    assert accounts.default_for(state, AgentKind.CODEX).id == "codex"
    assert accounts.default(state).id == "main"


def test_adds_a_codex_account_without_a_token() -> None:
    result = accounts.add_with_folder(accounts.initial(NOW), AgentKind.CODEX, "  Work  ", NOW)

    assert accounts.is_ok(result)
    added = value(result).accounts[-1]
    assert added.id == "work"
    assert added.name == "Work"
    assert added.agent == AgentKind.CODEX
    assert not added.is_main
    assert added.protected_token is None
    assert ids(value(result), AgentKind.CODEX) == ["codex", "work"]


def test_names_are_unique_per_agent_and_ids_across_all() -> None:
    state = value(accounts.add_with_token(accounts.initial(NOW), "Work", TOKEN, plain, NOW))

    codex = accounts.add_with_folder(state, AgentKind.CODEX, "Work", NOW)

    assert accounts.is_ok(codex)
    assert value(codex).accounts[-1].id == "work-2"
    assert accounts.add_with_folder(value(codex), AgentKind.CODEX, "work", NOW).error == AccountError.NAME_TAKEN
    assert accounts.add_with_folder(value(codex), AgentKind.CODEX, "Main", NOW).error == AccountError.NAME_TAKEN


@pytest.mark.parametrize(
    ("name", "expected_id"),
    [("Codex", "codex-2"), ("Main", "main-2"), ("Antigravity", "antigravity-2"), ("Claude", "claude-2")],
)
def test_reserved_ids_are_never_given_to_a_claude_subscription(name: str, expected_id: str) -> None:
    state = dataclasses.replace(
        accounts.initial(NOW),
        accounts=(
            dataclasses.replace(accounts.main_account(NOW), name="Personal"),
            dataclasses.replace(accounts.codex_main_account(NOW), name="Personal"),
        ),
    )

    added = value(accounts.add_with_token(state, name, TOKEN, plain, NOW))

    assert added.accounts[-1].id == expected_id


def test_the_default_is_kept_per_agent() -> None:
    state = value(accounts.add_with_token(accounts.initial(NOW), "Office", TOKEN, plain, NOW))
    state = value(accounts.add_with_folder(state, AgentKind.CODEX, "Work", NOW))

    state = value(accounts.set_default(state, "work"))
    state = value(accounts.set_default(state, "office"))

    assert accounts.default_for(state, AgentKind.CODEX).id == "work"
    assert accounts.default_for(state, AgentKind.CLAUDE).id == "office"


def test_removing_the_default_codex_account_falls_back_to_the_main_one() -> None:
    state = value(accounts.add_with_folder(accounts.initial(NOW), AgentKind.CODEX, "Work", NOW))
    state = value(accounts.set_default(state, "work"))

    removed = value(accounts.remove(state, "work"))

    assert accounts.default_for(removed, AgentKind.CODEX).id == "codex"
    assert accounts.remove(removed, "codex").error == AccountError.MAIN_IMMUTABLE


def test_a_default_of_another_agent_is_not_taken() -> None:
    state = dataclasses.replace(accounts.initial(NOW), default_codex_account_id="main")

    assert accounts.default_for(state, AgentKind.CODEX).id == "codex"


def test_codex_accounts_can_be_renamed_within_their_agent() -> None:
    state = value(accounts.add_with_folder(accounts.initial(NOW), AgentKind.CODEX, "Work", NOW))

    renamed = value(accounts.rename(state, "work", "Office"))

    found = accounts.find(renamed, "work")
    assert found is not None
    assert found.name == "Office"
    assert accounts.rename(renamed, "work", "main").error == AccountError.NAME_TAKEN
    assert accounts.is_ok(accounts.rename(renamed, "codex", "Personal"))


# Beyond the C# tests


def test_a_claude_subscription_can_have_a_folder_and_a_state_without_a_main_one_says_so() -> None:
    added = accounts.add_with_folder(accounts.initial(NOW), AgentKind.CLAUDE, "Work", NOW).value
    assert added is not None
    work = added.accounts[-1]
    assert (work.agent, work.has_folder, work.has_token, work.can_be_master) == (AgentKind.CLAUDE, True, False, True)
    empty = dataclasses.replace(accounts.initial(NOW), accounts=())
    with pytest.raises(ValueError, match="Codex has no subscriptions"):
        accounts.main_of(empty, AgentKind.CODEX)


def test_main_ids_and_main_accounts_per_agent() -> None:
    assert [accounts.main_id_of(agent) for agent in AgentKind] == ["main", "codex", "antigravity"]
    assert accounts.main_account_of(AgentKind.ANTIGRAVITY, NOW) == accounts.antigravity_main_account(NOW)
    assert accounts.main_account_of(AgentKind.CLAUDE, NOW).name == accounts.DEFAULT_MAIN_NAME
    assert {"main", "codex", "antigravity", "claude"} == accounts.RESERVED_IDS


def test_names_count_utf16_units_and_compare_without_case() -> None:
    state = accounts.initial(NOW)

    assert accounts.validate_name(state, AgentKind.CLAUDE, "x" * 32, None) is None
    assert accounts.validate_name(state, AgentKind.CLAUDE, "x" * 31 + "😀", None) == AccountError.NAME_TOO_LONG
    assert accounts.validate_name(state, AgentKind.CLAUDE, "MAIN", None) == AccountError.NAME_TAKEN
    assert accounts.validate_name(state, AgentKind.CLAUDE, "MAIN", "main") is None


def test_a_token_is_printable_ascii_with_the_prefix() -> None:
    assert accounts.is_valid_token(TOKEN)
    assert not accounts.is_valid_token(TOKEN + "é")
    assert not accounts.is_valid_token("sk-ant-" + "x" * 506)


def test_each_main_subscription_starts_as_its_agents_master() -> None:
    state = accounts.initial(NOW)

    assert [account.is_master for account in state.accounts] == [True, True, True]
    assert accounts.master_of(state, AgentKind.CLAUDE).id == accounts.MAIN_ID


def test_a_folder_becomes_the_master_and_a_token_cannot() -> None:
    state = with_work(value(accounts.add_with_folder(accounts.initial(NOW), AgentKind.CLAUDE, "Team", NOW)))

    team = value(accounts.set_master(state, "team"))

    assert accounts.master_of(team, AgentKind.CLAUDE).id == "team"
    assert accounts.master_on(team, None, AgentKind.CLAUDE) == accounts.find(team, "team")
    assert not accounts.find(team, accounts.MAIN_ID).is_master  # type: ignore[union-attr]
    assert accounts.master_of(team, AgentKind.CODEX).id == accounts.CODEX_MAIN_ID
    assert accounts.set_master(state, "work").error == AccountError.MASTER_NEEDS_FOLDER
    assert accounts.set_master(state, "nope").error == AccountError.NOT_FOUND


def test_a_removed_master_gives_way_to_the_main_subscription() -> None:
    state = value(accounts.add_with_folder(accounts.initial(NOW), AgentKind.CODEX, "Team", NOW))
    team = value(accounts.set_master(state, "team"))

    removed = value(accounts.remove(team, "team"))

    assert accounts.master_of(removed, AgentKind.CODEX).id == accounts.CODEX_MAIN_ID
    assert accounts.find(removed, accounts.CODEX_MAIN_ID).is_master  # type: ignore[union-attr]


def test_a_server_that_marks_no_master_has_its_main_one() -> None:
    server = dataclasses.replace(accounts.codex_main_account(NOW), machine_id="build-box", is_master=False)
    state = dataclasses.replace(accounts.initial(NOW), accounts=(*accounts.initial(NOW).accounts, server))

    assert accounts.master_on(state, "build-box", AgentKind.CODEX) == server
    assert accounts.master_on(state, "elsewhere", AgentKind.CODEX) is None
