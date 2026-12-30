"""The card's rows (UI.Tests/Components/Card/CardRowsTests.cs, AgentPresentationTests.cs, MonthlyLimitTests.cs: the
CardRows cases, with Linux paths; usage built as Core's UsageAggregator would build it)."""

from __future__ import annotations

import dataclasses
from datetime import timedelta

import pytest

from agents_toolkit.domain import accounts, sessions
from agents_toolkit.presentation.card import card_rows
from agents_toolkit.presentation.card.models import AccountRow, LimitLevel, LimitRow
from agents_toolkit.presentation.texts import Texts, texts_for
from agents_toolkit.protocol.models import (
    Account,
    AccountsState,
    AccountUsage,
    ActiveSession,
    AgentKind,
    FolderActivity,
    FolderProblem,
    FolderProblemKind,
    FolderState,
    Language,
    LaunchRequest,
    LimitWindow,
    SessionStatus,
    UsageWindow,
    WindowState,
)
from presentation.card.fakes import NOW, SITE, active_session, recent_session

EN = texts_for(Language.EN)
RU = texts_for(Language.RU)
PROJECTS = "/home/user/projects"


def work_account() -> Account:
    return Account(id="work", name="Work", is_main=False, created_at=NOW, agent=AgentKind.CLAUDE)


def two_accounts() -> AccountsState:
    return AccountsState(
        accounts=(accounts.main_account(NOW), work_account()),
        default_account_id="work",
        default_codex_account_id=accounts.CODEX_MAIN_ID,
        default_antigravity_account_id=accounts.ANTIGRAVITY_MAIN_ID,
    )


def window(percent: float, resets_in: timedelta | None = None, is_reset: bool = False) -> WindowState:
    return WindowState(percent=percent, resets_at=NOW + resets_in if resets_in is not None else None, is_reset=is_reset)


def agy_usage() -> AccountUsage:
    """Gemini 5h at 88% left, Gemini weekly at 70% left, Claude & GPT 5h at 4% left, seen two minutes ago."""
    return AccountUsage(
        account_id="antigravity",
        windows=(
            UsageWindow(
                window=LimitWindow.FIVE_HOUR, group="Gemini", state=window((1 - 0.88) * 100, timedelta(hours=1))
            ),
            UsageWindow(window=LimitWindow.WEEKLY, group="Gemini", state=window((1 - 0.7) * 100)),
            UsageWindow(
                window=LimitWindow.FIVE_HOUR, group="Claude & GPT", state=window((1 - 0.04) * 100, timedelta(hours=2))
            ),
        ),
        observed_at=NOW - timedelta(minutes=2),
        plan="Pro",
    )


def test_session_rows_describe_context_state_and_folder() -> None:
    row = card_rows.session(active_session(), EN, accounts.initial(NOW))

    assert row.title == "Fixing tests"
    assert row.details == "412k of 1M · working · site"
    assert row.percent_text == "41%"
    assert row.percent == 41
    assert row.has_percent
    assert not row.warn
    assert row.working
    assert row.proc_start == 777
    assert row.started_at == NOW


def test_session_rows_name_the_subscription_when_there_are_several_and_warn_when_full() -> None:
    session = active_session(status=SessionStatus.IDLE, percent=85, account_id="work")

    row = card_rows.session(session, RU, two_accounts())

    assert row.details == "412k из 1M · ждёт · site · Work"
    assert row.warn


def test_session_rows_without_context_data_say_so() -> None:
    row = card_rows.session(active_session(percent=None, used=None, window=None), EN, accounts.initial(NOW))

    assert row.details == "no context data yet · working · site"
    assert row.percent_text == "—"
    assert not row.has_percent


def test_account_rows_show_the_plan_limits_and_reset_countdowns() -> None:
    usage = sessions.usage_of(
        "main",
        window(23.4, timedelta(hours=2, minutes=14)),
        window(96, timedelta(days=3, hours=4)),
        NOW - timedelta(minutes=3),
    )
    main = accounts.main_account(NOW)

    row = card_rows.account(main, "Max 5x", usage, True, EN, NOW)
    with_agent = card_rows.account(main, "Max 5x", usage, True, EN, NOW, True)

    assert (row.name, row.plan, row.plan_name) == ("Main", "Max 5x", "Max 5x")
    assert (with_agent.plan, with_agent.plan_name) == ("Claude · Max 5x", "Max 5x")
    assert row.is_default
    assert not row.can_remove
    five_hour, weekly = row.five_hour, row.weekly
    assert five_hour is not None
    assert weekly is not None
    assert five_hour.label == "5-hour"
    assert five_hour.percent_text == "23%"
    assert five_hour.reset_text == "resets in 2h 14m"
    assert five_hour.level is LimitLevel.NORMAL
    assert weekly.level is LimitLevel.CRITICAL
    assert row.updated_text == "updated 3m ago"
    assert row.no_data_text is None


def test_a_subscription_names_its_agent_and_its_tooltip_reads_both_rings() -> None:
    usage = sessions.usage_of("main", window(23.4, timedelta(hours=2)), window(61, timedelta(days=3)), NOW)

    row = card_rows.account(accounts.main_account(NOW), "Max 5x", usage, True, EN, NOW)
    empty = card_rows.account(work_account(), None, None, False, EN, NOW)

    assert row.agent is AgentKind.CLAUDE
    assert row.five_hour_ring is not None
    assert row.five_hour_ring.percent == pytest.approx(23.4)
    assert row.long_ring is not None
    assert row.long_ring.percent == pytest.approx(61)
    assert row.tooltip == "Main · Max 5x\n5-hour 23% · Weekly 61%"
    assert empty.five_hour_ring is None
    assert empty.long_ring is None
    assert empty.tooltip == "Work"


def test_new_agent_starts_the_selected_tiles_agent_on_its_subscription() -> None:
    work = card_rows.account(work_account(), None, None, False, EN, NOW)
    agy = card_rows.account(accounts.antigravity_main_account(NOW), None, None, False, EN, NOW)

    assert work.new_agent_request(PROJECTS) == LaunchRequest(
        folder=PROJECTS, account_id="work", agent=AgentKind.CLAUDE, sign_in=False
    )
    assert agy.new_agent_request(PROJECTS) == LaunchRequest(
        folder=PROJECTS, account_id="antigravity", agent=AgentKind.ANTIGRAVITY, sign_in=False
    )
    assert work.launch_name == "Claude · Work"
    assert agy.launch_name == "Antigravity · Main"


def test_a_subscription_without_data_explains_where_limits_come_from() -> None:
    row = card_rows.account(work_account(), None, None, False, RU, NOW)

    assert row.plan == ""
    assert row.can_remove
    assert row.five_hour is None
    assert row.no_data_text == RU.no_usage_yet
    assert row.updated_text == ""


def test_a_reset_window_reads_as_reset_and_levels_follow_thresholds() -> None:
    usage = sessions.usage_of("main", window(0, is_reset=True), window(80, timedelta(days=1)), NOW)

    row = card_rows.account(accounts.main_account(NOW), None, usage, True, EN, NOW)

    assert row.five_hour is not None
    assert row.five_hour.reset_text == "reset"
    assert row.weekly is not None
    assert row.weekly.level is LimitLevel.CAUTION
    assert row.plan == ""


def test_recent_rows_show_folder_and_age() -> None:
    row = card_rows.recent(recent_session("abc", 2, "Release notes"), EN, NOW)

    assert row.title == "Release notes"
    assert row.details == "site · 2h ago"
    assert row.cwd == SITE


def test_codex_subscriptions_are_tiles_named_like_claude_ones_that_start_codex_on_their_folder() -> None:
    change = accounts.add_with_folder(accounts.initial(NOW), AgentKind.CODEX, "Work", NOW)
    assert change.value is not None
    state = change.value
    usage = AccountUsage(
        account_id="work",
        windows=sessions.pair(None, window(41, timedelta(hours=3)), None),
        observed_at=NOW - timedelta(minutes=1),
        plan="Pro",
    )
    found = accounts.find(state, "work")
    assert found is not None

    main = card_rows.account(accounts.main_of(state, AgentKind.CODEX), None, None, True, EN, NOW, True)
    work = card_rows.account(found, usage.plan, usage, False, EN, NOW, True)

    assert (main.agent, main.name, main.plan, main.plan_name) == (AgentKind.CODEX, "Main", "Codex", "")
    assert (work.name, work.plan, work.plan_name) == ("Work", "Codex · Pro", "Pro")
    assert not main.can_remove
    assert work.can_remove
    assert main.is_default
    assert work.launch_name == "Codex · Work"
    assert work.new_agent_request(PROJECTS) == LaunchRequest(
        folder=PROJECTS, account_id="work", agent=AgentKind.CODEX, sign_in=False
    )
    assert work.five_hour is not None
    assert work.five_hour.percent == 41
    assert main.no_data_text == EN.no_usage_yet


def test_codex_session_rows_name_the_subscription_only_when_codex_has_several() -> None:
    change = accounts.add_with_folder(accounts.initial(NOW), AgentKind.CODEX, "Work", NOW)
    assert change.value is not None
    with_work = change.value
    session = active_session(account_id="work", agent=AgentKind.CODEX)

    assert card_rows.session(session, EN, with_work).details == "412k of 1M · working · site · Work"
    assert (
        card_rows.session(dataclasses.replace(session, account_id="codex"), EN, accounts.initial(NOW)).details
        == "412k of 1M · working · site"
    )
    assert card_rows.session(active_session(account_id="main"), EN, with_work).details == "412k of 1M · working · site"
    assert (
        card_rows.session(dataclasses.replace(session, account_id=""), EN, with_work).details
        == "412k of 1M · working · site"
    )


def test_recent_codex_rows_keep_the_subscription_to_resume_on() -> None:
    recent = recent_session(
        "t1", 2, "Port importer", cwd="/home/user/importer", agent=AgentKind.CODEX, account_id="work"
    )

    assert card_rows.recent(recent, EN, NOW).account_id == "work"


def test_limit_and_account_rows_answer_what_the_card_shows() -> None:
    caution = LimitRow(label="5-hour", percent=82, percent_text="82%", reset_text="", level=LimitLevel.CAUTION)
    critical = dataclasses.replace(caution, level=LimitLevel.CRITICAL)
    account = AccountRow(
        id="main",
        name="Main",
        plan="",
        is_default=True,
        can_remove=False,
        limits=(caution,),
        no_data_text=None,
        updated_text="",
    )

    assert caution.is_caution
    assert not caution.is_critical
    assert critical.is_critical
    assert account.five_hour is caution
    assert account.weekly is None
    assert not account.has_no_data
    assert not account.has_updated
    assert not account.has_plan


def test_model_pools_become_columns_side_by_side_and_one_pool_stays_one_column() -> None:
    usage = agy_usage()

    row = card_rows.account(accounts.antigravity_main_account(NOW), usage.plan, usage, False, EN, NOW)
    none = card_rows.account(accounts.codex_main_account(NOW), None, None, False, EN, NOW)

    assert row.has_pools
    assert [group.name for group in row.limit_groups] == ["Gemini", "Claude & GPT"]
    assert [len(group.rows) for group in row.limit_groups] == [2, 1]
    assert [group.column for group in row.limit_groups] == [0, 1]
    assert row.limits[0].reset_text == EN.format_with(EN.resets_in, row.limits[0].reset_short)
    assert row.limits[1].reset_short == ""
    assert not none.has_pools
    assert none.limit_groups == ()


def test_agent_login_rows_show_grouped_limits_and_can_be_used_but_not_removed() -> None:
    usage = agy_usage()

    row = card_rows.account(accounts.antigravity_main_account(NOW), usage.plan, usage, False, EN, NOW)

    assert (row.id, row.agent, row.name, row.plan) == ("antigravity", AgentKind.ANTIGRAVITY, "Main", "Pro")
    assert not row.is_default
    assert not row.can_remove
    assert [limit.show_group for limit in row.limits] == [True, False, True]
    assert [limit.group for limit in row.limits] == ["Gemini", "Gemini", "Claude & GPT"]
    assert row.limits[1].reset_text == ""
    assert row.limits[2].level is LimitLevel.CRITICAL
    assert row.updated_text == "updated 2m ago"
    assert row == card_rows.account(accounts.antigravity_main_account(NOW), usage.plan, usage, False, EN, NOW)
    assert card_rows.account(accounts.codex_main_account(NOW), None, None, True, EN, NOW).is_default


def test_rings_take_the_busiest_window_of_each_length_across_pools() -> None:
    usage = agy_usage()

    row = card_rows.account(accounts.antigravity_main_account(NOW), usage.plan, usage, False, EN, NOW)

    assert row.five_hour_ring is not None
    assert row.five_hour_ring.percent == pytest.approx(96)
    assert row.five_hour_ring.group == "Claude & GPT"
    assert row.long_ring is not None
    assert row.long_ring.percent == pytest.approx(30)
    assert row.tooltip == "Main · Pro\n5-hour 96% (Claude & GPT) · Weekly 30% (Gemini)"


def test_agent_logins_without_data_say_where_it_comes_from() -> None:
    agy = card_rows.account(accounts.antigravity_main_account(NOW), None, None, False, EN, NOW)
    codex = card_rows.account(accounts.codex_main_account(NOW), None, None, False, RU, NOW)

    assert agy.no_data_text == EN.no_agy_data_yet
    assert codex.no_data_text == RU.no_usage_yet
    assert codex.name == "Основная"


def test_claude_rows_name_the_agent_only_when_others_are_listed() -> None:
    main = accounts.main_account(NOW)

    assert card_rows.account(main, "Max 5x", None, True, EN, NOW, True).plan == "Claude · Max 5x"
    work = card_rows.account(work_account(), EN.not_signed_in, None, False, EN, NOW, True)
    assert work.plan == "Claude · Not signed in"
    assert card_rows.account(main, "Max 5x", None, True, EN, NOW).plan == "Max 5x"


def test_session_rows_name_the_agent_and_a_pending_approval() -> None:
    state = AccountsState(
        accounts=(accounts.main_account(NOW), work_account()),
        default_account_id="main",
        default_codex_account_id=accounts.CODEX_MAIN_ID,
        default_antigravity_account_id=accounts.ANTIGRAVITY_MAIN_ID,
    )
    session = active_session(
        "c1",
        SessionStatus.WAITING,
        cwd="/home/user/projects/mobile",
        account_id="antigravity",
        agent=AgentKind.ANTIGRAVITY,
        percent=9,
        used=94_000,
        window=1_048_576,
        model=None,
    )

    row = card_rows.session(session, EN, state, True)
    unknown = card_rows.session(
        dataclasses.replace(session, status=SessionStatus.UNKNOWN, used_tokens=None), RU, state, True
    )

    assert row.details == "Antigravity · 94k of 1M · waiting for you · mobile"
    assert row.waiting
    assert not row.working
    assert row.agent is AgentKind.ANTIGRAVITY
    assert unknown.details == "Antigravity · данных о контексте пока нет · запущена · mobile"


def test_recent_rows_carry_the_agent_for_resume() -> None:
    recent = recent_session("t1", 2, "Port importer", cwd="/home/user/projects/importer", agent=AgentKind.CODEX)

    row = card_rows.recent(recent, EN, NOW, True)

    assert row.details == "Codex · importer · 2h ago"
    assert row.agent is AgentKind.CODEX


def test_the_monthly_window_reads_as_monthly_and_fills_the_inner_ring() -> None:
    usage = AccountUsage(
        account_id="codex",
        windows=(UsageWindow(window=LimitWindow.MONTHLY, group=None, state=window(7, timedelta(days=30))),),
        observed_at=NOW,
        plan="Free",
    )

    row = card_rows.account(accounts.codex_main_account(NOW), usage.plan, usage, False, EN, NOW)
    ru = card_rows.account(accounts.codex_main_account(NOW), usage.plan, usage, False, RU, NOW)

    assert [limit.label for limit in row.limits] == ["Monthly"]
    assert [limit.label for limit in ru.limits] == ["Месяц"]
    assert row.five_hour_ring is None
    assert row.long_ring is not None
    assert row.long_ring.window is LimitWindow.MONTHLY
    assert row.tooltip == "Main · Free\nMonthly 7%"


def test_the_weekly_window_wins_the_inner_ring_over_a_monthly_one() -> None:
    usage = AccountUsage(
        account_id="x",
        windows=(
            UsageWindow(window=LimitWindow.WEEKLY, group=None, state=window(20, timedelta(days=3))),
            UsageWindow(window=LimitWindow.MONTHLY, group=None, state=window(90, timedelta(days=20))),
        ),
        observed_at=NOW,
    )

    row = card_rows.account(accounts.codex_main_account(NOW), usage.plan, usage, False, EN, NOW)

    assert row.long_ring is not None
    assert row.long_ring.window is LimitWindow.WEEKLY


def test_a_limit_past_one_hundred_percent_is_clamped_but_says_so() -> None:
    usage = sessions.usage_of("main", window(104, timedelta(hours=1)), None, NOW)

    row = card_rows.account(accounts.main_account(NOW), None, usage, True, EN, NOW)

    assert row.five_hour is not None
    assert row.five_hour.percent == 100
    assert row.five_hour.percent_text == "100%"
    assert row.five_hour.level is LimitLevel.CRITICAL


def test_a_run_without_a_terminal_says_so_last_and_offers_no_window() -> None:
    run = dataclasses.replace(active_session(), headless=True)

    row = card_rows.session(run, EN, accounts.initial(NOW))

    assert row.details == "412k of 1M · working · site · no terminal"
    assert card_rows.session(run, RU, accounts.initial(NOW)).details.endswith("· без терминала")
    assert row.headless
    assert not row.show_focus
    assert row.can_open_folder


def test_a_detached_server_session_says_so_after_its_folder() -> None:
    detached = dataclasses.replace(
        active_session(), machine_id="build-server", launch="0123456789abcdef0123456789abcdef", detached=True
    )
    shown = dataclasses.replace(detached, detached=None)

    row = card_rows.session(detached, EN, accounts.initial(NOW))
    ru = card_rows.session(detached, RU, accounts.initial(NOW))
    attached = card_rows.session(shown, EN, accounts.initial(NOW))

    assert row.detached
    assert row.details == "412k of 1M · working · site · detached"
    assert ru.details == "412k из 1M · работает · site · отключена"
    assert not attached.detached
    assert attached.details == "412k of 1M · working · site"
    assert not card_rows.session(active_session(), EN, accounts.initial(NOW)).detached


def test_a_server_session_says_how_its_folder_s_files_stand_first_where_a_narrow_card_still_shows_it() -> None:
    copy = "/home/agents-toolkit/projects/site-0a1b2c3d"
    server = dataclasses.replace(active_session(cwd=copy), machine_id="build-server", detached=True)
    problem = FolderProblem(kind=FolderProblemKind.CONNECTION, detail="unexpected EOF")
    mapped = FolderState(
        machine_id="build-server", local_folder=PROJECTS + "/site", server_folder=copy, activity=FolderActivity.PAUSED
    )
    first_pass = dataclasses.replace(mapped, activity=FolderActivity.FIRST_PASS)
    in_step = dataclasses.replace(mapped, activity=FolderActivity.IN_STEP)
    failing = dataclasses.replace(in_step, problems=(problem,))
    state = accounts.initial(NOW)

    def details(mappings: tuple[FolderState, ...], texts: Texts = EN, active: ActiveSession = server) -> str:
        return card_rows.session(active, texts, state, False, NOW, mappings).details

    # The mark comes right after the server's name (none told here), "detached" stays last (U19).
    assert details((mapped,)) == "files: paused · 412k of 1M · working · site-0a1b2c3d · detached"
    assert details((mapped,), RU) == "файлы: пауза · 412k из 1M · работает · site-0a1b2c3d · отключена"
    assert details((first_pass,)).startswith("files: copying · ")
    assert details((first_pass,)).endswith("· detached")
    assert details((failing,), RU).startswith("файлы: ошибка · ")
    assert details((in_step,)) == "412k of 1M · working · site-0a1b2c3d · detached"
    assert details(()) == details((in_step,))
    assert details((mapped,), EN, dataclasses.replace(server, machine_id=None, detached=None)) == (
        "412k of 1M · working · site-0a1b2c3d"
    )


def test_rows_keep_their_machine_and_send_it_back() -> None:
    session = card_rows.session(
        dataclasses.replace(active_session(), machine_id="build-server"), EN, accounts.initial(NOW)
    )
    tile = card_rows.account(
        dataclasses.replace(accounts.main_account(NOW), machine_id="build-server"), None, None, False, EN, NOW
    )
    recent = card_rows.recent(dataclasses.replace(recent_session("abc"), machine_id="build-server"), EN, NOW)

    assert session.machine_id == "build-server"
    assert card_rows.session(active_session(), EN, accounts.initial(NOW)).machine_id is None
    assert tile.new_agent_request(PROJECTS).machine_id == "build-server"
    assert recent.to_session().machine_id == "build-server"


def test_a_claude_folder_shows_its_plan_and_is_not_the_master_until_made_one() -> None:
    folder = Account(id="team", name="Team", is_main=False, created_at=NOW, agent=AgentKind.CLAUDE)

    signed_in = card_rows.account(folder, "Max", None, False, RU, NOW)
    assert (signed_in.plan, signed_in.has_folder, signed_in.is_master) == ("Max", True, False)
    assert card_rows.account(folder, None, None, False, RU, NOW).plan == ""
    assert card_rows.account(dataclasses.replace(folder, is_master=True), None, None, False, RU, NOW).is_master
