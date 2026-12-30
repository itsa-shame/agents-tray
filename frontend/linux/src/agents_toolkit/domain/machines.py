"""The rules a server's values follow (Domain/Config/Machines/Machine.cs CheckedName, SshEndpoint.cs): a name as setup
and a rename store it, an address, a port and a login as ssh would read them. The Add machine form checks them before
the backend is asked; the backend checks them again."""

from __future__ import annotations

import re

from agents_toolkit.domain.value_checks import trimmed

DEFAULT_PORT = 22
MAX_NAME_LENGTH = 40
MAX_ADDRESS_LENGTH = 253
_MAX_PORT = 65535

_ADDRESS = re.compile(r"\A[A-Za-z0-9._:%\[\]-]+\Z")
_USER = re.compile(r"\A[A-Za-z_][A-Za-z0-9._-]{0,31}\Z")


def checked_name(name: str | None) -> str | None:
    """A server's name as it is stored: trimmed, 1 to 40 long, one line (no control character); None for one that is
    not."""
    value = trimmed(name, MAX_NAME_LENGTH)
    return value if value is not None and not any(_is_control(char) for char in value) else None


def is_address(address: str | None) -> bool:
    """A host name, an IPv4 address or an IPv6 one (with a zone): letters, digits and `. - _ : % [ ]`, not starting with
    a dash (ssh would read it as an option)."""
    return (
        address is not None
        and 0 < len(address) <= MAX_ADDRESS_LENGTH
        and address[0] != "-"
        and _ADDRESS.match(address) is not None
    )


def is_port(port: int) -> bool:
    return 1 <= port <= _MAX_PORT


def is_user(user: str | None) -> bool:
    """A login name as Debian and Ubuntu allow it: a letter or an underscore first, at most 32."""
    return user is not None and _USER.match(user) is not None


def _is_control(char: str) -> bool:
    """char.IsControl: C0, DEL and C1."""
    code = ord(char)
    return code < 0x20 or 0x7F <= code <= 0x9F
