"""What goes over the instance channel (backend/src/AgentsToolkit.Core/Instance/Protocol/InstanceProtocol.cs).

One request line from the client, UTF-8, ended by '\\n'. `show` and `exit` are the words every version sent (a second
start, the installers) and get no answer; an app that does not know a word closes the connection without a word.
"""

from __future__ import annotations

import enum

MAX_REQUEST_BYTES = 4 * 1024
REQUEST_TIMEOUT = 2.0
LOCK_NAME = "app.lock"
SOCKET_NAME = "app.sock"


class InstanceMessage(enum.Enum):
    SHOW = "show"
    EXIT = "exit"


def encode(message: InstanceMessage) -> bytes:
    return (message.value + "\n").encode("utf-8")


def decode(line: str) -> InstanceMessage | None:
    """The request on a line; None for anything else (a word with arguments, an unknown word)."""
    text = line.strip()
    for message in InstanceMessage:
        if text == message.value:
            return message
    return None
