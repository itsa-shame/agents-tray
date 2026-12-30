"""The folders left out of "New agent in" (Domain.Tests/Config/HiddenFoldersTests.cs)."""

from __future__ import annotations

from agents_toolkit.domain import hidden_folders


def test_a_folder_is_kept_once_by_its_key_case_aside() -> None:
    assert hidden_folders.create(["/home/user/site/", "/HOME/USER/SITE", "/tmp"]) == ("/home/user/site", "/tmp")


def test_hiding_and_showing_compare_folders_like_the_history() -> None:
    hidden = hidden_folders.hide((), "/home/user/site")

    assert hidden_folders.contains(hidden, "/home/user/site/")
    assert hidden_folders.hide(hidden, "/HOME/USER/SITE") is hidden
    assert hidden_folders.show(hidden, "/home/user/site/") == ()
    assert hidden_folders.equals(("/tmp", "/home/user/site"), ("/home/user/site/", "/TMP"))


def test_more_folders_than_the_limit_are_dropped() -> None:
    many = [f"/tmp/{index}" for index in range(hidden_folders.MAX_FOLDERS + 5)]

    assert len(hidden_folders.create(many)) == hidden_folders.MAX_FOLDERS
