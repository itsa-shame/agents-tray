from __future__ import annotations

import asyncio
import sys
from pathlib import Path

import pytest

from agents_toolkit.instance.protocol import InstanceMessage, decode, encode

linux_only = pytest.mark.skipif(sys.platform == "win32", reason="Unix sockets and flock")


def test_the_two_words_every_version_sends() -> None:
    assert decode("show\n") is InstanceMessage.SHOW
    assert decode("  exit ") is InstanceMessage.EXIT
    assert encode(InstanceMessage.EXIT) == b"exit\n"


def test_a_word_with_arguments_or_an_unknown_word_is_not_a_request() -> None:
    assert decode("launch claude work plan") is None
    assert decode("show now") is None
    assert decode("") is None


@linux_only
def test_a_second_start_finds_the_first_and_tells_it(tmp_path: Path) -> None:
    from agents_toolkit.instance.single_instance import SingleInstance, signal

    async def run() -> list[InstanceMessage]:
        first = SingleInstance.try_acquire(tmp_path)
        assert first is not None
        received: list[InstanceMessage] = []
        await first.serve(received.append)
        try:
            assert SingleInstance.try_acquire(tmp_path) is None
            assert await asyncio.to_thread(signal, tmp_path, InstanceMessage.SHOW)
            assert await asyncio.to_thread(signal, tmp_path, InstanceMessage.EXIT)
            await asyncio.sleep(0.1)
        finally:
            first.close()
        return received

    assert asyncio.run(run()) == [InstanceMessage.SHOW, InstanceMessage.EXIT]
    assert (tmp_path.stat().st_mode & 0o777) == 0o700


@linux_only
def test_a_crashed_app_s_socket_file_is_not_a_running_app(tmp_path: Path) -> None:
    from agents_toolkit.instance.single_instance import SingleInstance, signal

    (tmp_path / "app.sock").write_bytes(b"")

    assert not signal(tmp_path, InstanceMessage.SHOW)
    instance = SingleInstance.try_acquire(tmp_path)
    assert instance is not None
    instance.close()
