"""A run's output coloured line by line (WinUI.Tests/Components/Machines/OutputColorizerTests.cs)."""

from __future__ import annotations

import pytest

from agents_toolkit.presentation.machines.output_colorizer import OutputColorizer, OutputKind, OutputSpan, kind_of


def kinds_of(*lines: str) -> list[OutputKind]:
    colorizer = OutputColorizer()
    return [next(span.kind for span in colorizer.next(line) if span.kind is not OutputKind.LINK) for line in lines]


def test_apt_errors_carry_the_indented_lines_under_them_until_the_next_line_of_its_own() -> None:
    kinds = kinds_of(
        "Err:5 http://archive.example/ubuntu noble/universe amd64 Packages",
        "  Hash Sum mismatch",
        "   - SHA256:ce57756edcce0a5f7993ceb89057e1510148e04e3b85a066d780e4bc00485c8a",
        "Get:7 http://archive.example/ubuntu noble-security/multiverse amd64 Packages [68.4 kB]",
        "E: Unable to fetch some archives, maybe run apt-get update or try with --fix-missing?",
        "The following NEW packages will be installed:",
        "  tmux git",
    )

    assert kinds == [
        OutputKind.ERROR,
        OutputKind.ERROR,
        OutputKind.ERROR,
        OutputKind.QUIET,
        OutputKind.ERROR,
        OutputKind.PLAIN,
        OutputKind.PLAIN,
    ]


@pytest.mark.parametrize(
    ("line", "kind"),
    [
        ("W: Some index files failed to download.", OutputKind.WARNING),
        ("apt-get failed (attempt 1); fetching the lists again", OutputKind.WARNING),
        ("warning: setlocale: LC_ALL: cannot change locale", OutputKind.WARNING),
        ("error: could not lock config file", OutputKind.ERROR),
        ("curl: (6) Could not resolve host: example.invalid", OutputKind.ERROR),
        ("installed: tmux git bubblewrap ca-certificates curl", OutputKind.SUCCESS),
        ("done.", OutputKind.SUCCESS),
        ("✔ Claude Code successfully installed!", OutputKind.SUCCESS),
        ("Setting up tmux (3.4-1ubuntu0.1) ...", OutputKind.QUIET),
        ("Reading package lists...", OutputKind.QUIET),
        ("installing: tmux git", OutputKind.PLAIN),
        ("", OutputKind.PLAIN),
    ],
)
def test_a_line_is_coloured_by_what_it_says(line: str, kind: OutputKind) -> None:
    assert kind_of(line) is kind


def test_addresses_are_links_inside_the_line_but_not_in_faint_progress() -> None:
    colorizer = OutputColorizer()

    failed = colorizer.next("E: Failed to fetch http://archive.example/pool/perl.deb  Hash Sum mismatch")
    fetched = colorizer.next("Get:1 http://archive.example/ubuntu noble InRelease [256 kB]")

    assert failed == (
        OutputSpan("E: Failed to fetch ", OutputKind.ERROR),
        OutputSpan("http://archive.example/pool/perl.deb", OutputKind.LINK),
        OutputSpan("  Hash Sum mismatch", OutputKind.ERROR),
    )
    assert fetched == (OutputSpan("Get:1 http://archive.example/ubuntu noble InRelease [256 kB]", OutputKind.QUIET),)


def test_reset_forgets_the_error_above() -> None:
    colorizer = OutputColorizer()
    colorizer.next("E: Unable to fetch some archives")

    colorizer.reset()

    assert colorizer.next("  tmux") == (OutputSpan("  tmux", OutputKind.PLAIN),)


def test_a_line_that_may_still_grow_is_coloured_without_being_taken_as_given() -> None:
    colorizer = OutputColorizer()
    colorizer.next("E: Unable to fetch some archives")

    assert colorizer.peek("W: half a line")[0].kind is OutputKind.WARNING
    assert colorizer.next("  under the error")[0].kind is OutputKind.ERROR
