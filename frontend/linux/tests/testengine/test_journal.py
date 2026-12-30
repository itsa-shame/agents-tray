from __future__ import annotations

import json
from pathlib import Path

from agents_toolkit.testengine.journal import FILE_NAME, ActionJournal, JournalEntry, JournalOrigin


def test_entries_are_numbered_written_as_lines_and_handed_to_subscribers(tmp_path: Path) -> None:
    seen: list[JournalEntry] = []
    journal = ActionJournal(tmp_path)
    unsubscribe = journal.subscribe(seen.append)
    journal.append(
        JournalEntry(
            origin=JournalOrigin.ENGINE,
            kind="action",
            action="click",
            window="settings",
            target="settings-ok",
            element_type="CardButton",
            args={"button": "primary"},
        )
    )
    journal.append(JournalEntry(origin=JournalOrigin.APP, kind="window", action="closed", window="settings"))
    unsubscribe()
    journal.append(JournalEntry(origin=JournalOrigin.USER, kind="note", action="after unsubscribing"))
    journal.close()

    assert [entry.seq for entry in seen] == [1, 2]
    lines = (tmp_path / FILE_NAME).read_text(encoding="utf-8").splitlines()
    assert len(lines) == 3
    first = json.loads(lines[0])
    assert first["origin"] == "engine"
    assert first["target"] == "settings-ok"
    assert first["elementType"] == "CardButton"
    assert first["args"]["button"] == "primary"
    assert "before" not in first
    assert first["time"].endswith("+00:00")
    assert json.loads(lines[2])["seq"] == 3


def test_a_failing_subscriber_does_not_stop_the_journal(tmp_path: Path) -> None:
    journal = ActionJournal(tmp_path)

    def gone(_entry: JournalEntry) -> None:
        raise OSError("gone")

    journal.subscribe(gone)
    written = journal.append(JournalEntry(origin=JournalOrigin.APP, kind="shell", action="card-shown"))
    journal.close()

    assert written.seq == 1


def test_an_entry_keeps_csharp_names_and_leaves_its_nulls_out() -> None:
    entry = JournalEntry(origin=JournalOrigin.APP, kind="shell", action="card-hidden", seq=4)

    assert entry.to_json() == {"origin": "app", "kind": "shell", "action": "card-hidden", "seq": 4}


def test_a_journal_appends_to_the_file_of_an_earlier_start(tmp_path: Path) -> None:
    for _start in range(2):
        journal = ActionJournal(tmp_path)
        journal.append(JournalEntry(origin=JournalOrigin.APP, kind="shell", action="engine-started"))
        journal.close()

    assert len((tmp_path / FILE_NAME).read_text(encoding="utf-8").splitlines()) == 2
