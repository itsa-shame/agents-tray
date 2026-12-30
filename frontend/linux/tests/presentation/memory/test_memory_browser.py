"""The memory browser (the Windows client's MemoryBrowserViewModelTests.cs and MemoryPageEditTests.cs): the list with
who and when, the search, the filters, the order, the open page, its versions and its edit."""

from __future__ import annotations

import asyncio
from collections.abc import Callable
from dataclasses import replace
from datetime import UTC, datetime, timedelta

from agents_toolkit.presentation.memory.browser_list import MemorySort
from agents_toolkit.presentation.memory.browser_view_model import MemoryBrowserViewModel
from agents_toolkit.presentation.memory.browser_words import writer_name
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import (
    AgentKind,
    Language,
    MemoryDiffLine,
    MemoryDiffLineKind,
    MemoryPageInfo,
    MemoryPageText,
    MemoryPageVersion,
    MemorySaveOutcome,
    MemoryWriter,
    MemoryWriterKind,
)
from agents_toolkit.protocol.rpc import BackendError, BackendErrorCode
from presentation.settings.settings_fakes import run, settle

EN = texts_for(Language.EN)
DAY = datetime(2026, 12, 20, 12, 0, tzinfo=UTC)
CLAUDE = MemoryWriter(kind=MemoryWriterKind.AGENT, agent=AgentKind.CLAUDE, account_id="work", session_id="s1")
CODEX = MemoryWriter(kind=MemoryWriterKind.AGENT, agent=AgentKind.CODEX, machine_id="build")
IMPORT = MemoryWriter(kind=MemoryWriterKind.IMPORT, agent=AgentKind.CLAUDE)
UNKNOWN = MemoryWriter()


def _page(
    project: str, path: str, title: str, kind: str, added: int, added_by: MemoryWriter, changed: int = 0
) -> MemoryPageInfo:
    return MemoryPageInfo(
        workspace="default",
        project=project,
        path=path,
        title=title,
        kind=kind,
        added=DAY + timedelta(days=added),
        added_by=added_by,
        changed=DAY + timedelta(days=changed or added),
        changed_by=CODEX if changed else added_by,
        versions=2 if changed else 1,
    )


PORTS = _page("site", "facts/ports.md", "Ports", "fact", 0, CLAUDE, 3)
STYLE = _page("_global", "imported/claude/a.md", "a style", "rule", 1, IMPORT)
ZONE = _page("api", "facts/zone.md", "Zone", "fact", 2, UNKNOWN)


class FakeActions:
    def __init__(self, *pages: MemoryPageInfo) -> None:
        self.pages: Callable[[str], tuple[MemoryPageInfo, ...]] = lambda _query: pages
        self.text = MemoryPageText(body="# Ports\n\n8080", version_id="v1", can_edit=True)
        self.diff: tuple[MemoryDiffLine, ...] = ()
        self.outcome: Callable[[str], MemorySaveOutcome] = lambda _version: MemorySaveOutcome.SAVED
        self.drops = False
        self.asked = 0
        self.refuses = False
        self.queries: list[str] = []
        self.versions: list[str] = []
        self.saves: list[tuple[str, str]] = []

    async def memory_pages(self, query: str) -> tuple[MemoryPageInfo, ...]:
        self.queries.append(query)
        if self.refuses:
            raise BackendError(BackendErrorCode.FAILED, "the store is off")
        return self.pages(query)

    async def memory_page(self, page: MemoryPageInfo) -> MemoryPageText:
        return self.text

    async def memory_page_diff(self, page: MemoryPageInfo, version_id: str) -> tuple[MemoryDiffLine, ...]:
        self.versions.append(version_id)
        return self.diff

    async def save_memory_page(self, page: MemoryPageInfo, version_id: str, body: str) -> MemorySaveOutcome:
        self.saves.append((version_id, body))
        return self.outcome(version_id)

    async def drop_memory_edit(self) -> bool:
        self.asked += 1
        return self.drops

    def memory_writer_name(self, writer: MemoryWriter) -> str:
        return writer_name(EN, writer, lambda id: None if id == "gone" else id.upper(), lambda id: f"{id}-box")


async def _no_pause() -> None:
    await asyncio.sleep(0)


async def _opened(actions: FakeActions) -> MemoryBrowserViewModel:
    browser = MemoryBrowserViewModel(actions, EN, _no_pause)
    await browser.read_async()
    return browser


def _titles(browser: MemoryBrowserViewModel) -> list[str]:
    return [row.title for row in browser.rows]


def test_the_store_s_own_reports_are_listed_and_counted_only_when_asked_for() -> None:
    async def scenario() -> None:
        report = _page(
            "lab", "_lint/report.md", "Lint report", "lint-report", 5, MemoryWriter(kind=MemoryWriterKind.STORE)
        )
        browser = await _opened(FakeActions(STYLE, report, PORTS))
        assert _titles(browser) == ["Ports", "a style"] and browser.count_text == "2 of 2 pages"
        assert "lab" not in [option.value for option in browser.projects]

        browser.toggle_upkeep()
        assert _titles(browser) == ["Lint report", "Ports", "a style"] and browser.count_text == "3 of 3 pages"
        assert "lab" in [option.value for option in browser.projects]

        browser.toggle_upkeep()
        assert _titles(browser) == ["Ports", "a style"]

    run(scenario)


def test_a_session_s_summary_is_edited_with_a_note_on_what_becomes_of_the_edit() -> None:
    async def scenario() -> None:
        summary = _page("site", "sessions/s1.md", "Fix the login", "session", 4, CLAUDE)
        browser = await _opened(FakeActions(summary, PORTS))
        await browser.choose_async(summary)
        assert browser.open.can_edit and not browser.open.shows_session_note
        browser.open.edit()
        assert browser.open.shows_session_note
        browser.open.end_edit()
        await browser.choose_async(PORTS)
        browser.open.edit()
        assert not browser.open.shows_session_note

    run(scenario)


def test_the_list_shows_who_wrote_each_page_last_and_when_the_newest_first() -> None:
    async def scenario() -> None:
        browser = await _opened(FakeActions(STYLE, PORTS, ZONE))

        assert _titles(browser) == ["Ports", "Zone", "a style"]
        assert (
            browser.rows[0].written == f"changed {PORTS.changed.astimezone():%d.%m.%Y %H:%M} · Codex · server build-box"
        )
        assert browser.rows[1].written == f"added {ZONE.added.astimezone():%d.%m.%Y %H:%M} · author not recorded"
        assert browser.rows[2].written.endswith(" · import of Claude's notes")
        assert browser.rows[2].place == "all projects · rule"
        assert browser.count_text == "3 of 3 pages" and browser.empty_text == ""

    run(scenario)


def test_the_order_follows_the_choice_and_its_direction() -> None:
    async def scenario() -> None:
        browser = await _opened(FakeActions(STYLE, PORTS, ZONE))

        browser.choose_sort(MemorySort.TITLE)
        assert _titles(browser) == ["a style", "Ports", "Zone"]
        browser.turn()
        assert _titles(browser) == ["Zone", "Ports", "a style"]
        browser.choose_sort(MemorySort.ADDED)
        assert browser.is_descending and _titles(browser) == ["Zone", "a style", "Ports"]
        browser.choose_sort(MemorySort.PROJECT)
        assert _titles(browser) == ["a style", "Zone", "Ports"]
        browser.choose_sort(MemorySort.WRITER)
        assert _titles(browser) == ["Zone", "Ports", "a style"]

    run(scenario)


def test_the_filters_narrow_by_project_type_and_anyone_who_wrote_the_page() -> None:
    async def scenario() -> None:
        browser = await _opened(FakeActions(STYLE, PORTS, ZONE))

        # Added by Claude, changed by Codex since: found under both.
        assert "Claude · WORK" in [option.text for option in browser.writers]
        browser.choose_writer("Claude · WORK")
        assert _titles(browser) == ["Ports"] and browser.count_text == "1 of 3 pages"
        browser.choose_project("api")
        assert browser.empty_text == EN.memory_browser_no_match
        browser.choose_writer("")
        assert _titles(browser) == ["Zone"]
        browser.choose_project("")
        browser.choose_kind("fact")
        assert _titles(browser) == ["Ports", "Zone"]

    run(scenario)


def test_typing_searches_once_for_the_last_words_and_keeps_how_many_pages_there_are() -> None:
    async def scenario() -> None:
        actions = FakeActions()
        actions.pages = lambda query: (replace(ZONE, snippet="the zone"),) if query else (PORTS, STYLE, ZONE)
        browser = await _opened(actions)

        browser.query = "zo"
        browser.query = "zone "
        await settle()

        assert actions.queries == ["", "zone"]
        assert [row.snippet for row in browser.rows] == ["the zone"] and browser.count_text == "1 of 3 pages"

    run(scenario)


def test_a_refusal_is_told_the_rows_stay_and_the_next_reading_clears_it() -> None:
    async def scenario() -> None:
        actions = FakeActions(ZONE)
        browser = await _opened(actions)

        actions.refuses = True
        await browser.read_async()
        assert "the store is off" in (browser.error or "") and len(browser.rows) == 1

        actions.refuses = False
        actions.pages = lambda _query: ()
        await browser.read_async()
        assert browser.error is None and browser.empty_text == EN.memory_browser_empty

    run(scenario)


def test_the_same_pages_read_again_keep_their_rows_and_a_changed_open_page_is_read_anew() -> None:
    async def scenario() -> None:
        actions = FakeActions(ZONE)
        browser = await _opened(actions)
        await browser.choose_async(ZONE)
        rows = browser.rows

        await browser.read_async()
        assert browser.rows is rows

        changed = replace(ZONE, changed=ZONE.changed + timedelta(hours=1), changed_by=CLAUDE, versions=2)
        actions.pages = lambda _query: (changed,)
        await browser.read_async()
        await settle()
        assert browser.rows[0].is_selected and browser.open.page == changed

    run(scenario)


def test_a_page_opens_with_its_facts_text_and_versions_and_a_version_shows_what_it_changed() -> None:
    async def scenario() -> None:
        actions = FakeActions(PORTS)
        actions.text = replace(
            actions.text,
            versions=(
                MemoryPageVersion(id="v2", time=PORTS.changed, writer=CODEX),
                MemoryPageVersion(id="v1", time=PORTS.added, writer=CLAUDE),
            ),
        )
        actions.diff = (
            MemoryDiffLine(kind=MemoryDiffLineKind.REMOVED, text="old"),
            MemoryDiffLine(kind=MemoryDiffLineKind.ADDED, text="new"),
        )
        browser = await _opened(actions)
        await browser.choose_async(PORTS)

        page = browser.open
        assert (page.title, page.project_text, page.kind_text, page.session_text) == ("Ports", "site", "fact", "s1")
        assert page.added_text.endswith(" · Claude · WORK") and page.changed_text.endswith(
            " · Codex · server build-box"
        )
        assert [row.id for row in page.versions] == ["memory-version:now", "memory-version:v2", "memory-version:v1"]
        assert page.shows_markdown

        await page.show_version_async("v2")
        assert page.shows_diff and not page.shows_body
        assert [line.text for line in page.diff] == ["− old", "+ new"]
        actions.diff = ()
        await page.show_version_async("v1")
        assert page.is_diff_empty
        await page.show_version_async(None)
        assert page.shows_body and actions.versions == ["v2", "v1"]

    run(scenario)


def test_a_save_goes_over_the_version_it_was_made_from() -> None:
    async def scenario() -> None:
        actions = FakeActions(PORTS, ZONE)
        browser = await _opened(actions)
        await browser.choose_async(PORTS)
        page = browser.open

        page.edit()
        assert page.is_editing and not page.can_save
        page.draft = "# Ports\n\n9090"
        assert page.can_save
        await page.save_async()
        await settle()

        assert actions.saves == [("v1", "# Ports\n\n9090")]
        assert not page.is_editing and page.body == "# Ports\n\n9090" and len(actions.queries) == 2

    run(scenario)


def test_a_page_changed_meanwhile_keeps_the_edit_and_may_be_saved_over() -> None:
    async def scenario() -> None:
        actions = FakeActions(PORTS)
        browser = await _opened(actions)
        await browser.choose_async(PORTS)
        page = browser.open
        page.edit()
        page.draft = "mine"
        actions.text = replace(actions.text, version_id="v2")
        actions.outcome = lambda version: MemorySaveOutcome.SAVED if version == "v2" else MemorySaveOutcome.CONFLICT

        await page.save_async()
        assert page.is_conflict and page.error == EN.memory_edit_conflict and page.draft == "mine"
        await page.save_over_async()
        assert [version for version, _body in actions.saves] == ["v1", "v2"] and not page.is_editing

    run(scenario)


def test_an_edit_is_left_only_when_the_user_lets_it_go_and_a_reading_does_not_touch_it() -> None:
    async def scenario() -> None:
        actions = FakeActions(PORTS, ZONE)
        browser = await _opened(actions)
        await browser.choose_async(PORTS)
        browser.open.edit()
        browser.open.draft = "mine"

        await browser.choose_async(ZONE)
        assert actions.asked == 1 and browser.open.page == PORTS
        actions.pages = lambda _query: (replace(PORTS, changed=PORTS.changed + timedelta(days=1)), ZONE)
        await browser.read_async()
        assert browser.open.is_editing and browser.open.draft == "mine"

        actions.drops = True
        await browser.choose_async(ZONE)
        assert browser.open.page == ZONE and not browser.open.is_editing

    run(scenario)


def test_a_page_the_store_writes_itself_offers_no_edit() -> None:
    async def scenario() -> None:
        actions = FakeActions(PORTS)
        actions.text = replace(actions.text, can_edit=False)
        browser = await _opened(actions)
        await browser.choose_async(PORTS)

        assert browser.open.is_read_only and not browser.open.can_edit
        browser.open.edit()
        assert not browser.open.is_editing

    run(scenario)


def test_a_writer_is_worded_by_what_is_known_of_it() -> None:
    name = FakeActions().memory_writer_name
    assert name(replace(CLAUDE, account_id="gone")) == "Claude · gone"
    assert name(replace(CODEX, agent=None)) == "Agent · server build-box"
    assert name(replace(CODEX, machine_id=None)) == "Codex"
    assert name(MemoryWriter(kind=MemoryWriterKind.STORE)) == "the store's upkeep"
    assert name(MemoryWriter(kind=MemoryWriterKind.USER)) == "you"
