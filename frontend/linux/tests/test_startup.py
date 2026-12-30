from __future__ import annotations

import os
from pathlib import Path

from agents_toolkit.startup import StartupOptions


def test_the_switches_of_the_tray_app() -> None:
    options = StartupOptions.parse(["--show", "--screenshots", "shots", "--render-icons", "/tmp/icons"])

    assert options.show_card and not options.exit
    assert options.screenshot_folder == Path(os.path.abspath("shots"))
    assert options.icon_folder == Path(os.path.abspath("/tmp/icons"))
    assert options.is_screenshot_run


def test_a_switch_without_its_value_is_left_out() -> None:
    options = StartupOptions.parse(["--exit", "--screenshots"])

    assert options.exit
    assert options.screenshot_folder is None
    assert not options.is_screenshot_run


def test_an_empty_value_is_left_out() -> None:
    assert StartupOptions.parse(["--ui-test-control", "", "--show"]).test_control is None


def test_without_a_control_folder_there_is_no_engine() -> None:
    options = StartupOptions.parse(["--show", "--ui-test-artifacts-dir", "x", "--ui-test-native"])

    assert options.test_control is None
    assert options.test_artifacts_dir is None
    assert StartupOptions.parse(["--ui-test-control"]).test_control is None


def test_the_artifacts_default_to_the_control_folder_and_native_is_off() -> None:
    control = os.path.join("sbx", "c")
    options = StartupOptions.parse(["--ui-test-control", control])

    assert options.test_control == Path(os.path.abspath(control))
    assert options.test_artifacts_dir == Path(os.path.abspath(control)) / "artifacts"
    assert not options.test_native


def test_every_switch_of_the_test_engine_is_read() -> None:
    options = StartupOptions.parse(
        ["--show", "--ui-test-control", "c", "--ui-test-artifacts-dir", "out", "--ui-test-native"]
    )

    assert options.test_artifacts_dir == Path(os.path.abspath("out"))
    assert options.test_native
