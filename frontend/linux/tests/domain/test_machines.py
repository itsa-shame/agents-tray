"""A server's name, address, port and login as setup and a rename check them (Domain.Tests: MachinesTests,
SshEndpointTests)."""

from __future__ import annotations

import pytest

from agents_toolkit.domain import machines


@pytest.mark.parametrize(
    ("name", "stored"),
    [
        ("build box", "build box"),
        ("  сборка  ", "сборка"),
        ("", None),
        ("   ", None),
        ("two\nlines", None),
        ("tab\there", None),
        (None, None),
    ],
)
def test_a_server_name_is_trimmed_one_line_and_at_most_40(name: str | None, stored: str | None) -> None:
    assert machines.checked_name(name) == stored
    assert machines.checked_name("x" * 40) == "x" * 40
    assert machines.checked_name("x" * 41) is None


@pytest.mark.parametrize(
    "address", ["server.example", "203.0.113.10", "2001:db8::10", "[2001:db8::10]", "fe80::1%eth0"]
)
def test_host_names_and_addresses_pass(address: str) -> None:
    assert machines.is_address(address)


@pytest.mark.parametrize(
    "address", [None, "", "-oProxyCommand=x", "user@server.example", "server example", "server.example;rm"]
)
def test_an_address_ssh_would_read_otherwise_is_refused(address: str | None) -> None:
    assert not machines.is_address(address)


@pytest.mark.parametrize(
    ("user", "valid"),
    [
        ("agents-toolkit", True),
        ("_svc", True),
        ("root", True),
        ("-root", False),
        ("1user", False),
        ("user name", False),
        ("", False),
    ],
)
def test_a_login_name_is_checked(user: str, valid: bool) -> None:
    assert machines.is_user(user) is valid


def test_a_port_is_1_to_65535() -> None:
    assert machines.is_port(1)
    assert machines.is_port(65535)
    assert not machines.is_port(0)
    assert not machines.is_port(70000)
