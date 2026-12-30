"""Who wrote a page of the shared memory, in words (the Windows client's Components/Memory/Helpers/MemoryWords.cs)."""

from __future__ import annotations

from collections.abc import Callable

from agents_toolkit.domain import agents
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import MemoryWriter, MemoryWriterKind


def writer_name(
    t: Texts, writer: MemoryWriter, account: Callable[[str], str | None], machine: Callable[[str], str]
) -> str:
    """ "Claude · Work", "Codex · server build", "import of Claude's notes", "you", "author not recorded".

    `account`: a subscription's name by its id, None for one that is not there any more; `machine`: a server's."""
    match writer.kind:
        case MemoryWriterKind.IMPORT if writer.agent is not None:
            return t.format_with(t.memory_writer_import, agents.display_name(writer.agent))
        case MemoryWriterKind.USER:
            return t.memory_writer_user
        case MemoryWriterKind.STORE:
            return t.memory_writer_store
        case MemoryWriterKind.AGENT:
            name = agents.display_name(writer.agent) if writer.agent is not None else t.memory_writer_agent
            if writer.machine_id is not None:
                return f"{name} · {t.format_with(t.memory_writer_server, machine(writer.machine_id))}"
            if writer.account_id is not None:
                return f"{name} · {account(writer.account_id) or writer.account_id}"
            return name
        case _:
            return t.memory_writer_unknown
