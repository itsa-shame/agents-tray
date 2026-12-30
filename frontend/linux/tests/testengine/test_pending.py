from __future__ import annotations

import asyncio

from agents_toolkit.testengine.pending import PendingAnswers


def test_a_request_waits_for_the_answer_and_says_what_it_is_about() -> None:
    async def run() -> None:
        answers = PendingAnswers[str | None]()

        request = answers.request("folder")
        assert answers.waiting == "folder"
        assert not request.done()

        assert answers.answer("/home/user/site")
        assert await request == "/home/user/site"
        assert answers.waiting is None

    asyncio.run(run())


def test_an_early_answer_waits_for_the_next_request() -> None:
    async def run() -> None:
        answers = PendingAnswers[str | None]()

        assert not answers.answer("OK")

        assert await answers.request("dialog") == "OK"

    asyncio.run(run())


def test_cancelling_ends_every_open_request() -> None:
    async def run() -> None:
        answers = PendingAnswers[str | None]()
        first = answers.request(1)
        second = answers.request(2)

        answers.cancel_all(None)

        assert await first is None
        assert await second is None

    asyncio.run(run())


def test_a_request_whose_waiter_gave_up_is_no_longer_open() -> None:
    async def run() -> None:
        answers = PendingAnswers[str | None]()
        abandoned = answers.request("first")
        abandoned.cancel()
        later = answers.request("second")

        assert answers.waiting == "second"
        assert answers.answer("OK")
        assert await later == "OK"

    asyncio.run(run())
