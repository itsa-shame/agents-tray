"""A launch on a server in a folder without a mapping there (R6, R7): the review window asks first, the folder is mapped
with its answers (folders.map) and the launch made once more; a cancelled review launches nothing and says nothing; a
refusal is told as a launch error. While a server's launch call waits, "New agent" looks busy: the client marks the call
with an id of its own (the card shows the folder's first copy on the tile meanwhile) and settles it when it returns."""

from __future__ import annotations

import asyncio
import dataclasses
from datetime import timedelta

from agents_toolkit.domain import accounts
from agents_toolkit.presentation.card import pending_launches
from agents_toolkit.presentation.card.pending_launches import PendingLaunches
from agents_toolkit.presentation.shell.agent_actions_core import PLACEHOLDER_PREFIX
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol import api
from agents_toolkit.protocol.models import (
    Account,
    AgentKind,
    CrlfFacts,
    FolderActivity,
    FolderAnswers,
    FolderMapOutcomeMapped,
    FolderMapOutcomeRefused,
    FolderRefusal,
    FolderReview,
    FolderState,
    Language,
    LaunchOutcome,
    LaunchOutcomeAccessNotGiven,
    LaunchOutcomeFolderNotMapped,
    LaunchOutcomeStarted,
    LaunchRequest,
    LineEndingChoice,
    OfferedServer,
    ServerAccessAnswer,
    ServerAccessOffer,
)
from agents_toolkit.protocol.rpc import BackendErrorCode
from presentation.shell.fakes import (
    NOW,
    Params,
    Shell,
    make_accounts,
    make_config,
    make_shell,
    raises,
    returns,
    settle,
    tile,
)

EN = texts_for(Language.EN)
RU = texts_for(Language.RU)
SERVER = "build-server"
SITE = "/home/user/Projects/site"
LAUNCH = "0123456789abcdef0123456789abcdef"
REVIEW = FolderReview(
    machine_id=SERVER,
    local_folder=SITE,
    repository=True,
    git_ignores=("bin/", "obj/"),
    ignores=("!/.env.example",),
    ignored_now=("bin/",),
    crlf=CrlfFacts(files=4550, uncommitted=False),
)
MAPPED = FolderMapOutcomeMapped(
    folder=FolderState(
        machine_id=SERVER,
        local_folder=SITE,
        server_folder="/home/agents-toolkit/projects/site-0a1b2c3d",
        activity=FolderActivity.FIRST_PASS,
    )
)
NOT_MAPPED = LaunchOutcomeFolderNotMapped(review=REVIEW)
GIVEN = ServerAccessAnswer(servers=("docs",), guides=True, memory=False, agent_sessions=False)
OFFER = ServerAccessOffer(
    machine_id=SERVER,
    servers=(OfferedServer(name="docs", has_secrets=False),),
    guides=2,
    memory=False,
    agent_sessions=False,
    last=dataclasses.replace(GIVEN, servers=()),
)
NOT_ASKED = LaunchOutcomeAccessNotGiven(offer=OFFER)
STARTED = LaunchOutcomeStarted(launch_id=LAUNCH)
ANSWERS = FolderAnswers(ignores=("!/.env.example", "*.tmp"), line_endings=LineEndingChoice.LF)


class Watched:
    """The launch ids the actions tell, and "New agent"'s busy look they make (as the controller feeds the card)."""

    def __init__(self, shell: Shell) -> None:
        self.started: list[str] = []
        self.returned: list[str] = []
        self.busy_at_calls: list[bool] = []
        self.launches: PendingLaunches = pending_launches.NONE
        self.waiting: list[tuple[str, LaunchRequest]] = []
        self.reviews: list[tuple[FolderReview, bool]] = []
        self.answer: FolderAnswers | None = ANSWERS
        shell.actions.launch_started.connect(self._started)
        shell.actions.launch_call_returned.connect(self._returned)
        shell.actions.launch_waiting.connect(self.waiting.append)
        shell.actions.review_folder = self._review

    async def _review(self, review: FolderReview, for_launch: bool) -> FolderAnswers | None:
        """The review window: noted, answered with `answer` (None: cancelled)."""
        self.reviews.append((review, for_launch))
        await asyncio.sleep(0)
        return self.answer

    def _started(self, launch_id: str) -> None:
        self.started.append(launch_id)
        self.launches = self.launches.started(launch_id, NOW)

    def _returned(self, launch_id: str) -> None:
        self.returned.append(launch_id)
        self.launches = self.launches.settled(launch_id, NOW)


def server_shell(language: Language = Language.EN) -> tuple[Shell, Watched]:
    server_main = Account(
        id=accounts.MAIN_ID, name="Main", is_main=True, created_at=NOW, agent=AgentKind.CLAUDE, machine_id=SERVER
    )
    state = make_accounts()
    shell = make_shell(
        app_config=make_config(language=language),
        accounts_state=dataclasses.replace(state, accounts=(*state.accounts, server_main)),
    )
    return shell, Watched(shell)


def launch_on_server(shell: Shell) -> None:
    shell.actions.new_agent_on(dataclasses.replace(tile(accounts.MAIN_ID, name="Main"), machine_id=SERVER), SITE)


def answer_in_turn(shell: Shell, *outcomes: LaunchOutcome, watched: Watched | None = None) -> None:
    """launch.launch answered with `outcomes` in turn; `watched` notes whether "New agent" looked busy at each call."""
    queue = iter(outcomes)

    def answer(_: Params) -> object:
        if watched is not None:
            watched.busy_at_calls.append(watched.launches.is_busy)
        return next(queue)

    shell.backend.answers[api.LAUNCH_LAUNCH] = answer


def test_a_folder_without_a_mapping_is_reviewed_mapped_with_the_answers_and_launched_again() -> None:
    async def scenario() -> None:
        shell, watched = server_shell()
        answer_in_turn(shell, NOT_MAPPED, STARTED, watched=watched)
        shell.backend.answers[api.FOLDERS_MAP] = returns(MAPPED)

        launch_on_server(shell)
        await settle()

        assert shell.backend.methods() == [api.LAUNCH_LAUNCH, api.FOLDERS_MAP, api.LAUNCH_LAUNCH]
        first, again = shell.backend.launched()
        assert first == again
        assert (again.machine_id, again.folder) == (SERVER, SITE)
        assert shell.backend.params_of(api.FOLDERS_MAP) == [
            {
                "machineId": SERVER,
                "folder": SITE,
                "answers": {"ignores": ["!/.env.example", "*.tmp"], "lineEndings": "lf"},
            }
        ]
        assert watched.reviews == [(REVIEW, True)]
        assert [request for _, request in watched.waiting] == [first]
        assert shell.dialogs.told() == []
        assert watched.busy_at_calls == [True, True]
        (placeholder, started) = watched.started
        assert placeholder.startswith(PLACEHOLDER_PREFIX)
        assert watched.waiting[0][0] == placeholder
        assert (started, watched.returned) == (LAUNCH, [placeholder])
        assert watched.launches.is_busy  # until launch.settled names the started launch
        assert not watched.launches.settled(LAUNCH, NOW).is_busy

    asyncio.run(scenario())


def test_the_user_is_asked_what_the_server_may_have_after_the_folder_and_the_launch_carries_the_answer() -> None:
    async def scenario() -> None:
        shell, watched = server_shell()
        answer_in_turn(shell, NOT_MAPPED, NOT_ASKED, STARTED)
        shell.backend.answers[api.FOLDERS_MAP] = returns(MAPPED)
        asked: list[ServerAccessOffer] = []

        async def answer(offer: ServerAccessOffer) -> ServerAccessAnswer | None:
            asked.append(offer)
            return GIVEN

        shell.actions.ask_access = answer
        launch_on_server(shell)
        await settle()

        assert asked == [OFFER]
        assert [request.access for request in shell.backend.launched()] == [None, None, GIVEN]
        assert shell.dialogs.told() == []
        assert watched.started[-1] == LAUNCH

    asyncio.run(scenario())


def test_a_cancelled_question_launches_nothing_and_says_nothing() -> None:
    async def scenario() -> None:
        shell, watched = server_shell()
        answer_in_turn(shell, NOT_ASKED, STARTED)

        async def cancelled(_: ServerAccessOffer) -> ServerAccessAnswer | None:
            return None

        shell.actions.ask_access = cancelled
        launch_on_server(shell)
        await settle()

        assert shell.backend.methods() == [api.LAUNCH_LAUNCH]
        assert shell.dialogs.told() == []
        assert not watched.launches.is_busy

    asyncio.run(scenario())


def test_a_cancelled_review_launches_nothing_and_says_nothing() -> None:
    async def scenario() -> None:
        shell, watched = server_shell()
        watched.answer = None
        answer_in_turn(shell, NOT_MAPPED, STARTED)

        launch_on_server(shell)
        await settle()

        assert shell.backend.methods() == [api.LAUNCH_LAUNCH]
        assert shell.dialogs.told() == []
        assert watched.returned == watched.started
        assert not watched.launches.is_busy

    asyncio.run(scenario())


def test_a_refused_mapping_is_told_as_a_launch_error_and_nothing_is_launched_again() -> None:
    async def scenario() -> None:
        for texts, language in ((EN, Language.EN), (RU, Language.RU)):
            shell, watched = server_shell(language)
            shell.backend.answers[api.LAUNCH_LAUNCH] = returns(NOT_MAPPED)
            refusal = FolderMapOutcomeRefused(reason=FolderRefusal.GIT_FAILED, detail="fatal: bad object HEAD")
            shell.backend.answers[api.FOLDERS_MAP] = returns(refusal)

            launch_on_server(shell)
            await settle()

            assert shell.backend.methods() == [api.LAUNCH_LAUNCH, api.FOLDERS_MAP]
            refused = texts.refusal_text(FolderRefusal.GIT_FAILED, "fatal: bad object HEAD")
            assert shell.dialogs.told() == [(texts.launch_error, texts.format_with(texts.folder_map_refused, refused))]
            assert watched.returned == watched.started
            assert not watched.launches.is_busy

        assert EN.format_with(EN.folder_map_refused, "x") == "The folder could not be prepared on the server: x"
        assert RU.format_with(RU.folder_map_refused, "x") == "Не удалось подготовить папку на сервере: x"

    asyncio.run(scenario())


def test_a_refusal_without_a_detail_is_worded_by_its_reason() -> None:
    async def scenario() -> None:
        shell, _ = server_shell()
        shell.backend.answers[api.LAUNCH_LAUNCH] = returns(NOT_MAPPED)
        refusal = FolderMapOutcomeRefused(reason=FolderRefusal.FOLDER_MISSING, detail="")
        shell.backend.answers[api.FOLDERS_MAP] = returns(refusal)

        launch_on_server(shell)
        await settle()

        assert shell.dialogs.told() == [
            (EN.launch_error, EN.format_with(EN.folder_map_refused, EN.refusal_folder_missing))
        ]

    asyncio.run(scenario())


def test_a_mapping_the_backend_cannot_make_is_told_and_the_busy_look_ends() -> None:
    async def scenario() -> None:
        shell, watched = server_shell()
        shell.backend.answers[api.LAUNCH_LAUNCH] = returns(NOT_MAPPED)
        message = "build-server is not connected"
        shell.backend.answers[api.FOLDERS_MAP] = raises(message, BackendErrorCode.MACHINE_UNAVAILABLE)

        launch_on_server(shell)
        await settle()

        assert shell.dialogs.told() == [(EN.launch_error, message)]
        assert len(watched.started) == 1
        assert watched.returned == watched.started
        assert not watched.launches.is_busy

    asyncio.run(scenario())


def test_a_folder_still_not_mapped_after_mapping_is_told_once_with_its_folder() -> None:
    async def scenario() -> None:
        shell, _ = server_shell()
        shell.backend.answers[api.LAUNCH_LAUNCH] = returns(NOT_MAPPED)
        shell.backend.answers[api.FOLDERS_MAP] = returns(MAPPED)

        launch_on_server(shell)
        await settle()

        assert shell.backend.methods() == [api.LAUNCH_LAUNCH, api.FOLDERS_MAP, api.LAUNCH_LAUNCH]
        assert shell.dialogs.told() == [(EN.launch_error, EN.format_with(EN.folder_map_refused, SITE))]

    asyncio.run(scenario())


def test_a_mapped_folder_launches_at_once_and_a_local_launch_is_not_marked() -> None:
    async def scenario() -> None:
        shell, watched = server_shell()
        shell.backend.answers[api.LAUNCH_LAUNCH] = returns(STARTED)

        launch_on_server(shell)
        await settle()
        server_marks = (list(watched.started), list(watched.returned))
        shell.actions.new_agent(SITE)
        await settle()

        assert api.FOLDERS_MAP not in shell.backend.methods()
        placeholder = server_marks[0][0]
        assert server_marks == ([placeholder, LAUNCH], [placeholder])
        assert watched.started[2:] == [LAUNCH]
        assert watched.returned == [placeholder]

    asyncio.run(scenario())


def test_a_placeholder_settled_after_its_launch_s_own_id_keeps_the_card_busy() -> None:
    placeholder = PLACEHOLDER_PREFIX + "1"
    launches = pending_launches.NONE.started(placeholder, NOW)

    launches = launches.started(LAUNCH, NOW).settled(placeholder, NOW)

    assert launches.is_busy
    assert not launches.settled(LAUNCH, NOW).is_busy
    assert not pending_launches.NONE.started(placeholder, NOW).fresh(NOW + timedelta(minutes=5)).is_busy


def test_a_launch_cancelled_during_its_review_maps_nothing_and_says_nothing() -> None:
    async def scenario() -> None:
        shell, watched = server_shell()
        answer_in_turn(shell, NOT_MAPPED, STARTED)
        shell.backend.answers[api.FOLDERS_MAP] = returns(MAPPED)
        shell.backend.answers[api.LAUNCH_CANCEL] = returns(True)

        async def cancelled_meanwhile(review: FolderReview, for_launch: bool) -> FolderAnswers | None:
            watched.reviews.append((review, for_launch))
            shell.actions.cancel_launches([watched.started[0]])
            return ANSWERS

        shell.actions.review_folder = cancelled_meanwhile
        launch_on_server(shell)
        await settle()

        (request,) = shell.backend.launched()
        assert request.call_id == watched.started[0]
        assert shell.backend.methods() == [api.LAUNCH_LAUNCH, api.LAUNCH_CANCEL]
        assert shell.backend.params_of(api.LAUNCH_CANCEL) == [{"id": request.call_id}]
        assert shell.dialogs.told() == []
        assert watched.returned == [request.call_id]

    asyncio.run(scenario())


def test_a_launch_cancelled_while_its_folder_was_mapped_unmaps_it_and_keeps_the_copy() -> None:
    async def scenario() -> None:
        shell, watched = server_shell()
        answer_in_turn(shell, NOT_MAPPED, STARTED)
        shell.backend.answers[api.LAUNCH_CANCEL] = returns(True)
        shell.backend.answers[api.FOLDERS_UNMAP] = returns(None)

        def mapped_while_cancelled(_: Params) -> object:
            shell.actions.cancel_launches([watched.started[0]])
            return MAPPED

        shell.backend.answers[api.FOLDERS_MAP] = mapped_while_cancelled
        launch_on_server(shell)
        await settle()

        assert api.LAUNCH_LAUNCH not in shell.backend.methods()[2:]
        assert shell.backend.params_of(api.FOLDERS_UNMAP) == [
            {"machineId": SERVER, "folder": SITE, "deleteCopy": False}
        ]
        assert shell.dialogs.told() == []

    asyncio.run(scenario())
